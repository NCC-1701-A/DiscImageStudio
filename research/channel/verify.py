"""Independent sector, Q-subcode, file and waveform checks for CD Extra research."""
from pathlib import Path
import sys, hashlib, itertools, json, subprocess, binascii, wave, csv
from collections import Counter
import numpy as np

exe, disk, results = (Path(a).resolve() for a in sys.argv[1:])
results.mkdir(parents=True, exist_ok=True)

def sha(b):
    return hashlib.sha256(b).hexdigest()

def require(ok, msg):
    if not ok:
        raise RuntimeError(msg)

def unpack_time(p):
    def decimal(b):
        require((b & 15) < 10 and b < 160, 'invalid BCD')
        return (b >> 4) * 10 + b % 16
    m,s,f=map(decimal,p)
    require(s < 60 and f < 75, 'MSF')
    return (m*60+s)*75+f

def check_q(data, count, start, audio):
    require(len(data)==96*count,'subcode length')
    for i in range(count):
        raw=data[96*i:96*i+96]
        q=np.packbits((np.frombuffer(raw,np.uint8)>>6)&1).tobytes()
        require(int.from_bytes(q[10:],'big') == (binascii.crc_hqx(q[:10],0)^65535), 'Q CRC')
        require(q[6]==0 and unpack_time(q[7:10])==start+i+150, 'absolute MSF')
        pause=False
        if not audio:
            want=(65,3,1,i)
        elif i<300:
            want=(1,1,1,i)
        elif i<452:
            want=(1,2,0,451-i)
            pause=True
        else:
            want=(1,2,1,i-452)
        require((*q[:3],unpack_time(q[3:6]))==want, 'track control/index mismatch')
        require(all((b & 191)==(128 if pause else 0) for b in raw),'pause or R-W')
    return sha(data)

def run(src,kind,start,phase=0,offset=0,count=0):
    args=[str(exe),str(src),str(disk/'restore'),str(kind),str(start),str(phase),
          '300','452' if kind==1 else '0',str(offset),str(count)]
    sectors,frames,bits,peak=map(int,subprocess.check_output(args,text=True).split())
    require(frames==(sectors+2)*98 and bits==frames*588,'flush or frame count')
    read=(disk/'restore').read_bytes()
    require(read==src.read_bytes(),'recovered bytes mismatch')
    q=check_q((disk/'restore.sub').read_bytes(),sectors,start,kind==1) if kind!=2 else None
    if not count:
        return read,q
    f2=np.fromfile(disk/'restore.f2',np.uint8).reshape(-1,32)
    signal=np.fromfile(disk/'restore.levels',np.uint8).reshape(-1,588)
    return read,q,f2,signal,peak,frames

def files(img,base,joliet,first,end):
    # Read the emitted ISO9660 directory tree independently from the .NET writer.
    desc=img[(16+joliet)*2048:(17+joliet)*2048]
    require(desc[:7]==bytes([1+joliet])+b'CD001\x01','volume descriptor')
    if joliet: require(desc[88:91] in (b'%/@',b'%/C',b'%/E'),'Joliet escape')
    def both(p):
        a,b=int.from_bytes(p[:4],'little'),int.from_bytes(p[4:8],'big')
        require(a==b,'endianness mismatch')
        return a
    volume=both(desc[80:88])
    require(volume==base+len(img)//2048-150,'absolute volume size')
    def record(rec):
        block=both(rec[2:10])
        size=both(rec[10:18])
        require(not size or (base<=block and block*2048+size<=volume*2048),'extent range')
        require(not size or block*2048+size<=first*2048 or block>=end,'file overlaps drawing')
        j=(block-base)*2048
        return img[j:j+size] if size else b''
    out={}
    def walk(blob,root):
        require(len(root.parts)<16,'directory depth')
        i=0
        while i<len(blob):
            n=blob[i]
            if n==0:
                i=(i//2048+1)*2048
                continue
            rec=blob[i:i+n];i+=n
            require(len(rec)==n and n>=34,'bad record')
            label=rec[33:33+rec[32]]
            if label in (b'\0',b'\1'): continue
            name=label.decode('utf-16-be' if joliet else 'ascii').removesuffix(';1')
            p=root/name
            if rec[25]&2:
                walk(record(rec),p)
            else:
                require(p.as_posix() not in out,'duplicate path')
                out[p.as_posix()]=sha(record(rec))
    walk(record(desc[156:190]),Path('.'))
    return out

def samples(wav):
    with wave.open(str(wav),'rb') as w:
        require((w.getnchannels(),w.getframerate(),w.getsampwidth())==(2,44100,2),'WAV format')
        b=w.readframes(w.getnframes())
        return b+b'\0'*(-len(b)%2352)

music=samples(disk/'track1.wav')+bytes(152*2352)+samples(disk/'track2.wav')
audio,qhash=run(disk/'music.bin',1,0)
require(audio==music and len(music)==755*2352,'audio, gap, or padding')
expected={f.relative_to(disk/'files').as_posix():sha(f.read_bytes()) for f in (disk/'files').rglob('*') if f.is_file()}
require(len(expected)==5,'file count')
text=(disk/'text.bin').read_bytes()
require(len(text)>0 and len(text)%18==0,'CD-TEXT')
print('PCM + padding + 152-sector gap OK, Q CRC and INDEX OK, files:',expected,flush=True)
manifest={'source_files':expected,'music_sha256':sha(audio),'program_subcode_sha256':qhash,
          'cd_text_pack_sha256':sha(text),'track_starts':[0,452],'music_end':755,'leadout':757,
          'predicted_session2':12157,'cases':[]}
palette=np.array([list(bytes.fromhex(v)) for v in [
    'b6b6b6b6b6b6b6b6b6b6b6b6b6b6b6b6b6b6b6b632b6b2b6',
    'a9a9a949a9a9a9a9a9a9a9a9a9a9a9a9a9a9a9a9baa9a9a9',
    '262626262621262626262626262626262626262626262626',
    'ed3ded3d3d3d3d3deded3d3d3d3d3d3d3d3deded3d3d3d3d']],dtype=np.uint8)
# Sample long, uniform texture runs only. The CIRC history of 109 frames
# must be identical in color class. Exclude sample boundaries.
def classify(pcm):
    a=np.frombuffer(pcm,np.uint8).reshape(-1,24)
    ids=np.full(len(a),-1)
    for i,v in enumerate(palette):
        ids[(a==v).all(axis=1)]=i
    ids[:109]=-1
    return [np.convolve((ids==i).astype(int),np.ones(110,dtype=int),'full')[:len(ids)]==110 for i in range(4)]

def spectra(levels,regions):
    # A 1-D power spectrum, not a prediction of perceived color.
    # 1.2 m/s * sin(20 degrees) / (75 * 98) gives nm per frame; divide by FFT bin.
    freq=np.arange(79,140)
    out=[]
    for m in regions:
        require(m.sum()>0,'missing steady state swatch')
        waves=levels[m].astype(float)*2-1
        ft=np.fft.rfft(waves,axis=1)
        out.append(np.mean(np.abs(ft[:,freq])**2,axis=0))
    return np.stack(out)

def similarities(s,ref):
    norm=lambda a:a/np.linalg.norm(a,axis=1,keepdims=True)
    return norm(s)@norm(ref).T

pcm=(disk/'rgbk.pcm').read_bytes()
summary=[]
spec=[]
prefixes=sorted(base.with_suffix('.json') for base in disk.glob('*.base'))  # exclude ISO sidecars
require(len(prefixes)==4,'layout count')
for path in prefixes:
    p=json.loads(path.read_text(encoding='utf-8-sig'))
    start=p['start']
    require((p['track1'],p['track2'],p['second'],p['musicEnd'],p['leadout'],p['predicted'])==
        (300,303,452,755,757,12157),'CD Extra audio layout changed')
    require(start==12157+(7 if p['measured'] else 0),'session bias')
    first,end=p['first'],p['end']
    offset=first-start+3
    length=256
    require(start+offset+length<=end,'sample bounds')
    base=path.with_suffix('.base').read_bytes()
    src=path.with_suffix('.rgbk')
    before,after=(first-start)*2048,(end-start)*2048
    require(len(base)==(p['volume']+150)*2048,'postgap')
    refdata=pcm[start*2352:(start+len(base)//2048)*2352]
    (disk/'reference').write_bytes(refdata)
    _,_,target,light,_,_=run(disk/'reference',2,start,0,offset,length)
    regions=classify(refdata[offset*2352:(offset+length)*2352])
    target_ps=spectra(light,regions)
    baseline,q0,_,mono,_,_=run(path.with_suffix('.base'),0,start,0,offset,length)
    mono_ps=spectra(mono,regions)
    def log_ps(kind,phase,ps):
        for name,row in zip('RGBK',ps):
            spec.append([path.stem,kind,phase,name,*row])
    log_ps('RGBK reference',0,target_ps)
    log_ps('original',0,mono_ps)
    print(path.stem,'uniform frames R G B K:',[int(m.sum()) for m in regions],flush=True)
    # Compare on the same disc, keeping timing and every non-drawing byte. The
    # column of a given input byte is displaced by phase in the F1 frame.
    # Select its intended byte in the calibrated case. As a separate control,
    # test a candidate blue texture invariant under all four-byte shifts.
    raw=np.frombuffer(refdata,np.uint8).reshape(-1,2352)
    original=src.read_bytes()
    cooked=np.frombuffer(original,np.uint8).reshape(-1,2048)
    lo,hi=first-start,end-start
    query=raw[lo:hi,16:2064]
    scramble=cooked[lo:hi]^query
    require(np.all(scramble==scramble[0]),'scrambler must reset with each sector')
    flat=raw.copy().reshape(-1,24)
    blue=(flat==palette[2]).all(axis=1)
    require(blue.any(),'blue swatch')
    flat[blue]=0x26
    invariant=flat.reshape(-1,2352)[lo:hi,16:2064]
    hashes={}
    for mode,phase in itertools.product(('direct','calibrated','blue-repeat'),range(0,24,4)):
        if mode=='direct':
            version=original
        else:
            sample=invariant if mode=='blue-repeat' else raw[lo:hi,16+phase:2064+phase]
            version=original[:before]+(scramble^sample).tobytes()+original[after:]
        if phase==0 and mode=='calibrated':
            require(version==original,'zero displacement')
        if mode=='blue-repeat':
            lanes=np.array([0,1,8,9,16,17,2,3,10,11,18,19])^1
            n=hi-lo
            inner=n//4
            group=phase//4
            def gate(k): return (inner*k+15)//16
            # Independent constant-pitch calculation for this 24.5..27.5 mm fixture.
            # Use absolute positions and keep boundary tolerances below 1% of a wedge.
            idx=np.arange((n-inner)*98)
            distance=((first+inner)*98+idx+.5)*16./98
            growth=(27.5**2-24.5**2)/(2*13100*16)
            pos=((np.sqrt(24.5**2+2*growth*distance)-24.5)/growth/(2*np.pi)%1)*6
            u=pos-group
            row=idx*7//len(idx)
            frame=idx%98
            in_wedge=(u>.09)&(u<.91)
            # Interior payload lanes after the 2-frame, 4*j, and even-slot delays.
            safe=(frame>=49)&(frame<86)&(u>.34)&(u<.90)&(idx%(len(idx)//7)>60)
            colors=np.array([0,1,2,2,0,3,3])[row]
            colors[row==4]=np.array([0,1,1,2,2,0,3])[frame[row==4]//14]
            tick=(u-.5)/.13+(group+1)/2
            bars=(tick>=0)&(tick<group+1)&(np.abs(tick%1-.5)<.29)
            colors[(row==6)&bars]=0
            labels=palette[colors][:,lanes].copy()
            labels[row==3]=38
            # Blue B is an invariant reference. Demand complete decoded positions
            # for every swatch in each matching compensation group, plus the ID ticks.
            for ext in ('.stream','.iso'):
                product=path.with_suffix(ext).read_bytes()
                require(product[after:]==baseline[after:],'tail and outer files')
                require(files(product,start,True,first,end)==expected,'product Joliet mismatch')
                require(Counter(files(product,start,False,first,end).values())==Counter(expected.values()),'product ISO mismatch')
                data=np.frombuffer(product[before:after],np.uint8).reshape(-1,2048)^scramble
                for k in range(8):
                    v=data[gate(k):gate(k+1)]
                    opposite=k if k in (0,7) else 7-k
                    w=data[gate(8+opposite):gate(9+opposite)]
                    require(len(v)>1 and np.all(v==v[0]) and np.all(w==v[0]),'paired sweeps')
                require(np.all(data[0]==38),'blue reference')
                require(np.all(data[gate(7)]==np.tile(palette[3],98)[16:2064]),'dark reference')
                require(np.all(data[gate(group+1),:2048-phase]==data[gate(1),phase:]),'blend phase')
                restored,qtest,physical,_,_,_=run(path.with_suffix(ext),0,start,phase,lo,n)
                require(qtest==q0 and files(restored,start,True,first,end)==expected, 'field channel readback')
                control=physical.reshape(-1,98,32)[:inner,49:86,:12]
                for k in [1+group,14-group]:
                    ref=palette[np.array([0,1,1,2,2,0,3])[np.arange(49,86)//14]][:,lanes]
                    require(np.all(control[gate(k):gate(k+1)]==ref),'matched controls')
                observed=physical[inner*98:,:12]
                for band in range(6):
                    selected=safe&(row==band)
                    require(selected.sum()>20 and np.all(observed[selected]==labels[selected]),
                            f'chart prefix {path.stem} {ext} {phase} {band}')
                # First lane needs only three frames of history, even near a label tick.
                sample=(frame>=6)&(frame<86)&in_wedge&(row==6)&(np.abs(np.abs(tick%1-.5)-.29)>.025)
                require(np.all(observed[sample,0]==labels[sample,0]),'ID tick or gap')
                for j in range(group+1):
                    require(np.any(sample&bars&(np.floor(tick)==j)),f'missing tick {j}')
            print('MATCH-TEST verified chart, ID ticks, paired controls, CIRC and readback',path.stem,phase,flush=True)
        variant=disk/'variant.bin'
        variant.write_bytes(version)
        got,q,f2,waves,peak,frames=run(variant,0,start,phase,offset,length)
        hashes[f'{mode}-{phase}']=sha(got)
        require(q0==q and got[:before]==baseline[:before] and got[after:]==baseline[after:] and
                got[before:after]!=baseline[before:after],'protected area or Q changed')
        require(files(got,start,True,first,end)==expected,'Joliet mismatch')
        require(Counter(files(got,start,False,first,end).values())==Counter(expected.values()),'ISO mismatch')
        require(sha((disk/'music.bin').read_bytes())==sha(music) and text==(disk/'text.bin').read_bytes(),'first session changed')
        ps=spectra(waves,regions)
        log_ps(mode,phase,ps)
        match=similarities(ps,target_ps)
        same=(f2[:,:20]==target[:,:20])
        row=[path.stem,mode,phase,len(got)//2048,frames,peak,round(float(same.mean()),6),
             round(float(same.all(axis=1).mean()),6),*np.round(match.diagonal(),6),
             ''.join('RGBK'[c] for c in match.argmax(axis=1)),
             *np.round(np.diag(match)-np.max(np.where(np.eye(4,dtype=bool),-1,match),axis=1),6)]
        summary.append(row)
        print('PASS',*row,flush=True)
    manifest['cases'].append({**p,'id':path.stem,'track_sha256':hashes,'q_sha256':q,
        'mono_nearest':''.join('RGBK'[c] for c in similarities(mono_ps,target_ps).argmax(axis=1)),
        'steady_frames':[int(m.sum()) for m in regions]})
require(len(summary)==72,'matrix')
(results/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf8')
for name,head,rows in [
    ('matrix',['layout','mode','phase','sectors','channel_frames_including_flush','peak_abs_DSV','prefix_symbol_fraction',
               'prefix_frame_fraction','R_cos','G_cos','B_cos','K_cos','nearest','R_margin','G_margin','B_margin','K_margin'],summary),
    ('spectrum',['layout','mode','phase','swatch',*range(79,140)],spec)]:
    with (results/(name+'.csv')).open('w',newline='',encoding='utf8') as f:
        w=csv.writer(f);w.writerow(head);w.writerows(rows)
print('72 data round trips, both ISO trees and first-session PCM verified. No physical drive.',flush=True)
