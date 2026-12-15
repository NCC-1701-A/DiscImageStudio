// CD Extra channel experiment. In-memory simulation, no drive access.
// ECMA-130, 2nd edition: sections 14-22 and annexes A-E.
// https://ecma-international.org/wp-content/uploads/ECMA-130_2nd_edition_june_1996.pdf
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstring>
#include <fstream>
#include <iostream>
#include <stdexcept>
#include <string>
#include <vector>
using namespace std;
using U=uint8_t;
using Bytes=vector<U>;
void check(bool ok,const char* detail){ if(!ok) throw runtime_error(detail); }
Bytes readFile(const string& path){
    ifstream s(path,ios::binary); check(bool(s),"missing input"); return {istreambuf_iterator<char>(s),{}};
}
void save(const string& path,const Bytes& data){
    ofstream s(path,ios::binary); s.write((const char*)data.data(),data.size()); check(bool(s),"write");
}
U gf[256][256],alpha[256],maskTable[2340];
uint32_t crcTable[256];
void init(){
    for(int i=0;i<256;i++){
        unsigned c=i;
        for(int j=0;j<8;j++) c=(c>>1)^((c&1)?0xd8018001:0);
        crcTable[i]=c;
        for(int j=0;j<256;j++){
            int x=i,r=0;
            for(int b=j;b;b>>=1){
                if(b&1) r^=x;
                x=(x<<1)^((x&128)?0x11d:0);
            }
            gf[i][j]=U(r);
        }
    }
    alpha[0]=1; for(int i=1;i<256;i++) alpha[i]=gf[2][alpha[i-1]];
    int state=1;
    for(auto &v:maskTable) for(int i=0;i<8;i++){
        v|=U((state&1)<<i);
        state=(state>>1)|(((state^(state>>1))&1)<<14);
    }
    check(maskTable[0]==1 && maskTable[1]==128 && maskTable[2]==0 && maskTable[3]==96,"scrambler seed");
}
U bcd(int n){check(n>=0&&n<=99,"BCD"); return U(n/10*16+n%10);}
void msf(U* a,int lba){a[0]=bcd(lba/4500);a[1]=bcd(lba/75%60);a[2]=bcd(lba%75);}
unsigned edc(const U* p){
    unsigned c=0; for(int i=0;i<2064;i++) c=(c>>8)^crcTable[(c^p[i])&255];
    return c;
}
// P and Q are shortened two-parity RS codes. Check by polynomial evaluation
// separately from the shift-register encoder.
void ecc(U* src,int major,int minor,int step,int inc,bool verify){
    int n=major*minor;
    for(int k=0;k<major;k++){
        int pos=(k/2)*step+(k&1); U a=0,b=0;
        for(int m=0;m<minor;m++){
            U value=src[pos]; pos+=inc; if(pos>=n) pos-=n;
            a=gf[2][a]^value; b^=value;
        }
        U &hi=src[n+k], &lo=src[n+major+k];
        if(!verify){
            hi=gf[244][gf[4][a]^b]; // inverse of 3 is 244
            lo=hi^b;
        } else {
            check((b^hi^lo)==0 && (gf[2][gf[2][a]^hi]^lo)==0,"Mode 1 ECC");
        }
    }
}
void protect(U* p,const U* data,int lba){
    memset(p,0,2352); memset(p+1,255,10); msf(p+12,lba+150); p[15]=1;
    memcpy(p+16,data,2048);
    unsigned c=edc(p); for(int j=0;j<4;j++) p[2064+j]=U(c>>(8*j));
    ecc(p+12,86,24,2,86,false); ecc(p+12,52,43,86,88,false);
    for(int i=0;i<2340;i++) p[i+12]^=maskTable[i];
}
void recover(U* p,U* data,int lba){
    // Independent implementation of the descrambler recurrence.
    uint32_t bits=1;
    for(int i=12;i<2352;i++){
        p[i]^=U(bits);
        bits=(bits>>8)|(((bits^(bits>>1))&0xff)<<7);
    }
    U head[16]={};memset(head+1,255,10);msf(head+12,lba+150);head[15]=1;
    check(!memcmp(head,p,16),"sector sync or address");
    unsigned c=0;
    for(int i=0;i<2068;i++){
        c^=p[i]; for(int j=0;j<8;j++) c=(c>>1)^((c&1)?0xd8018001:0);
    }
    check(!c,"EDC"); for(int i=2068;i<2076;i++) check(p[i]==0,"reserved");
    ecc(p+12,86,24,2,86,true);ecc(p+12,52,43,86,88,true);
    memcpy(data,p+16,2048);
}
struct RS {
    int n,k;
    uint32_t lut[32][256]{};
    RS(int length,int parity):n(length),k(parity){
        // Construct the systematic parity transform from the four syndromes.
        U h[4][32]{};
        for(int i=0;i<4;i++) for(int j=0;j<n;j++) h[i][j]=alpha[i*(n-1-j)];
        for(int i=0;i<4;i++){
            U pivot=h[i][k+i];check(pivot!=0,"parity pivot"); int inv=1;
            while(gf[inv][pivot]!=1) inv++;
            for(int j=0;j<n;j++) h[i][j]=gf[inv][h[i][j]];
            for(int r=0;r<4;r++) if(r!=i){
                U c=h[r][k+i];
                for(int j=0;j<n;j++) h[r][j]^=gf[c][h[i][j]];
            }
        }
        for(int j=0;j<n;j++) if(j<k||j>=k+4) for(int a=0;a<256;a++)
            for(int i=0;i<4;i++) lut[j][a]|=uint32_t(gf[a][h[i][j]])<<(8*i);
    }
    void encode(U* w)const {
        uint32_t p=0;for(int j=0;j<n;j++) p^=lut[j][w[j]];
        for(int j=0;j<4;j++) w[k+j]=U(p>>(8*j));
    }
    void verify(const U* w)const {
        for(int i=0;i<4;i++){
            U s=0;for(int j=0;j<n;j++) s=gf[alpha[i]][s]^w[j];
            check(!s,n==32?"C1 syndrome":"C2 syndrome");
        }
    }
};
// The input bytes have the on-wire pair order before the F1 swap.
// C2 first delays the even stereo pairs. Then slot j travels 4*j frames.
// Add two complete sectors of padding to drain the finite delay lines.
constexpr int lanes[]={0,1,8,9,16,17,2,3,10,11,18,19,4,5,12,13,20,21,6,7,14,15,22,23};
Bytes circ(const Bytes& raw,int phase,const RS& c1,const RS& c2){
    int frames=int(raw.size()/24)+196;
    Bytes stage(frames*32),f2(frames*32);
    for(int t=0;t<frames;t++){
        U w[28]={};
        for(int j=0;j<24;j++){
            int p=(t-(j<12?2:0))*24+(lanes[j]^1)-phase;
            if(unsigned(p)<raw.size()) w[j<12?j:j+4]=raw[p];
        }
        c2.encode(w);
        for(int j=0;j<28;j++) if(t+4*j<frames) stage[(t+4*j)*32+j]=w[j];
    }
    for(int t=0;t<frames;t++){
        U* w=&stage[t*32];c1.encode(w);
        for(int j=0;j<32;j++){
            int f=t+1-(j&1);
            if(f<frames) f2[f*32+j]=w[j]^(((j>=12&&j<16)||j>=28)?255:0);
        }
    }
    // The first delayed parity symbols originate in zero codewords.
    for(int j:{12,14,28,30}) f2[j]=255;
    return f2;
}
Bytes inverse(const Bytes& f2,int phase,const RS& c1,const RS& c2){
    int frames=int(f2.size()/32);
    Bytes r((frames-196)*24),stage(frames*32);
    for(int t=0;t<frames-1;t++){
        U* w=&stage[t*32];
        for(int j=0;j<32;j++){
            w[j]=f2[(t+(j%2==0))*32+j];
            if((j>=12&&j<=15)||j>=28) w[j]^=255;
        }
        c1.verify(w);
    }
    for(int t=0;t<frames-109;t++){
        U w[28];
        for(int j=0;j<28;j++) w[j]=stage[(t+4*j)*32+j];
        c2.verify(w);
        for(int pair=0;pair<6;pair++) for(int b=0;b<4;b++){
            int p=(t-((pair%2)==0?2:0))*24+pair*4+b-phase;
            int j=(pair%2)*16+(b/2)*6+(pair/2)*2+1-b%2;
            if(unsigned(p)<r.size()) r[p]=w[j];
        }
    }
    return r;
}

// ECMA-130 table D.1, indexed by the 8-bit symbol. Last two codes are S0 and S1.
constexpr int efm[]={
    0x1220,0x2100,0x2420,0x2220,0x1100,0x0110,0x0420,0x0900,0x1240,0x2040,0x2440,0x2240,
    0x1040,0x0040,0x0440,0x0840,0x2020,0x2080,0x2480,0x0820,0x1080,0x0080,0x0480,0x0880,
    0x1210,0x2010,0x2410,0x2210,0x1010,0x0210,0x0410,0x0810,0x0020,0x2108,0x0220,0x0920,
    0x1108,0x0108,0x1020,0x0908,0x1248,0x2048,0x2448,0x2248,0x1048,0x0048,0x0448,0x0848,
    0x0100,0x2088,0x2488,0x2110,0x1088,0x0088,0x0488,0x0888,0x1208,0x2008,0x2408,0x2208,
    0x1008,0x0208,0x0408,0x0808,0x1224,0x2124,0x2424,0x2224,0x1124,0x0024,0x0424,0x0924,
    0x1244,0x2044,0x2444,0x2244,0x1044,0x0044,0x0444,0x0844,0x2024,0x2084,0x2484,0x0824,
    0x1084,0x0084,0x0484,0x0884,0x1204,0x2004,0x2404,0x2204,0x1004,0x0204,0x0404,0x0804,
    0x1222,0x2122,0x2422,0x2222,0x1122,0x0022,0x1024,0x0922,0x1242,0x2042,0x2442,0x2242,
    0x1042,0x0042,0x0442,0x0842,0x2022,0x2082,0x2482,0x0822,0x1082,0x0082,0x0482,0x0882,
    0x1202,0x0248,0x2402,0x2202,0x1002,0x0202,0x0402,0x0802,0x1221,0x2121,0x2421,0x2221,
    0x1121,0x0021,0x0421,0x0921,0x1241,0x2041,0x2441,0x2241,0x1041,0x0041,0x0441,0x0841,
    0x2021,0x2081,0x2481,0x0821,0x1081,0x0081,0x0481,0x0881,0x1201,0x2090,0x2401,0x2201,
    0x1090,0x0201,0x0401,0x0890,0x0221,0x2109,0x1110,0x0121,0x1109,0x0109,0x1021,0x0909,
    0x1249,0x2049,0x2449,0x2249,0x1049,0x0049,0x0449,0x0849,0x0120,0x2089,0x2489,0x0910,
    0x1089,0x0089,0x0489,0x0889,0x1209,0x2009,0x2409,0x2209,0x1009,0x0209,0x0409,0x0809,
    0x1120,0x2111,0x2490,0x0224,0x1111,0x0111,0x0490,0x0911,0x0241,0x2101,0x0244,0x0240,
    0x1101,0x0101,0x0090,0x0901,0x0124,0x2091,0x2491,0x2120,0x1091,0x0091,0x0491,0x0891,
    0x1211,0x2011,0x2411,0x2211,0x1011,0x0211,0x0411,0x0811,0x1102,0x0102,0x2112,0x0902,
    0x1112,0x0112,0x1022,0x0912,0x2102,0x2104,0x0249,0x0242,0x1104,0x0104,0x0422,0x0904,
    0x0122,0x2092,0x2492,0x0222,0x1092,0x0092,0x0492,0x0892,0x1212,0x2012,0x2412,0x2212,
    0x1012,0x0212,0x0412,0x0812,0x0801,0x0012};
constexpr int syncWord=0x801002;
struct State {int zeros=1; bool eleven=true;};
struct Choice {int bits,delta,sign; State end;};
struct Set {Choice choices[4]; int size=0;};
Set options[22][259];
int reverseEFM[16384];
bool push(State& s,int v,bool header=false){
    if(v==0) return ++s.zeros<=10;
    if(s.zeros<2||s.zeros>10||(s.zeros==10&&s.eleven&&!header)) return false;
    s.eleven=(s.zeros==10);s.zeros=0;return true;
}
void tables(){
    fill_n(reverseEFM,16384,-1);
    for(int i=0;i<258;i++){
        check(reverseEFM[efm[i]]==-1,"duplicate EFM");reverseEFM[efm[i]]=i;
    }
    for(int z=0;z<=10;z++) for(int l=0;l<2;l++) for(int x=0;x<=258;x++){
        auto &set=options[z*2+l][x];
        for(int m:{4,2,1,0}){
            if(x==258&&m!=4&&m!=0) continue;
            Choice c{m,0,1,{z,l!=0}};bool legal=true;
            int code=(m<<14)|(x==258?0:efm[x]);
            for(int i=16;i>=(x==258?14:0);i--){
                int b=(code>>i)&1;
                if(!push(c.end,b)){legal=false;break;}
                if(b) c.sign=-c.sign;
                c.delta+=c.sign;
            }
            if(x==258 && (c.end.zeros<2||c.end.zeros>=10)) legal=false;
            if(legal) set.choices[set.size++]=c;
        }
    }
}
// Program-area Q subcode: relative and absolute time, INDEX and inverted CRC-16.
// The fixture has track 1, its following pause, track 2 and a separate Mode 1 track.
unsigned crc16(const U* q){
    unsigned c=0;
    for(int i=0;i<10;i++){
        c^=unsigned(q[i])<<8;
        for(int b=0;b<8;b++) c=((c<<1)^((c&0x8000)?0x1021:0))&65535;
    }
    return c^65535;
}
struct Track {int start,first,second;bool audio;};
array<int,98> subcode(Track tr,int sector){
    int lba=tr.start+sector;
    bool pause=tr.audio && sector>=tr.first && sector<tr.second;
    int track=tr.audio?(tr.second==0||sector<tr.first?1:2):3;
    U q[12]={};q[0]=tr.audio?0x01:0x41;q[1]=bcd(track);q[2]=pause?0:1;
    msf(q+3,track==2?(pause?tr.second-sector-1:sector-tr.second):sector);
    msf(q+7,lba+150);
    unsigned c=crc16(q);q[10]=U(c>>8);q[11]=U(c);
    array<int,98> out{};out[0]=256;out[1]=257;
    for(int i=0;i<96;i++) out[i+2]=(pause?128:0)|(((q[i/8]>>(7-i%8))&1)<<6);
    return out;
}
struct Channel {
    int dsv=0,level=1,peak=0,polarity=1,run=0;
    uint32_t window=0;
    long long samples=0,headers=0;
    State state;
    Bytes record;
    int frame[588]{},cursor=0;
    void emit(int value,int width){
        for(int i=width-1;i>=0;i--){
            if((value>>i)&1) level=-level;
            dsv+=level;peak=max(peak,abs(dsv));
            frame[cursor++]=level;
        }
    }
    void symbol(int x){
        auto &o=options[state.zeros*2+state.eleven][x];
        check(o.size>0,"no valid merge");
        int best=0,score=10000000;
        for(int j=0;j<o.size;j++){
            int cost=abs(dsv+level*o.choices[j].delta);
            if(cost<score){score=cost;best=j;}
        }
        auto &c=o.choices[best];state=c.end;
        emit(c.bits,3);
        if(x<258) emit(efm[x],14);
    }
    int transfer(int ctrl,const U* src,U* output,bool capture){
        cursor=0;emit(syncWord,24);state={1,true};
        symbol(ctrl);for(int j=0;j<32;j++) symbol(src[j]);symbol(258);
        check(cursor==588,"length");
        // Reverse NRZI from the actual levels. Independently scan for frame sync
        // across word and frame boundaries, then decode the EFM words.
        int transitions[588];
        for(int i=0;i<588;i++){
            int v=frame[i]!=polarity;polarity=frame[i];transitions[i]=v;
            if(capture) record.push_back(polarity>0?1:0);
            window=((window<<1)|v)&0xffffff;
            if(window==syncWord){check(i==23,"spurious sync");headers++;}
            if(i==23) check(window==syncWord,"sync lost");
            if(v){
                if(samples!=0) check(run>=2&&run<=10,"RLL");
                run=0;
            } else run++;
            samples++;
        }
        int recovered=-1;
        for(int j=0;j<33;j++){
            int word=0;for(int i=27+j*17;i<41+j*17;i++) word=(word<<1)|transitions[i];
            int v=reverseEFM[word];
            if(!j){check(v==ctrl,"subcode"); recovered=v;} else {
                check(v>=0&&v<256,"invalid channel word");
                output[j-1]=U(v);
            }
        }
        return recovered;
    }
};
template<class F>void reject(F f){
    bool rejected=false;try{f();}catch(const runtime_error&){rejected=true;}
    check(rejected,"undetected damage");
}
void faults(const RS& c1,const RS& c2){
    check(gf[3][244]==1,"field");
    Bytes data(2048,13),p(2352),copy(2048);
    protect(p.data(),data.data(),12345);
    for(int offset:{12,16,2064,2076,2248,2351}){
        auto q=p;q[offset]^=1;reject([&]{recover(q.data(),copy.data(),12345);});
    }
    recover(p.data(),copy.data(),12345);check(copy==data,"sector");
    U c[32]={1};reject([&]{c1.verify(c);});reject([&]{c2.verify(c);});
    for(int x=0;x<258;x++) check(reverseEFM[efm[x]]==x,"EFM inverse");
}
int main(int argc,char** argv)try{
    init();tables(); RS c1(32,28),c2(28,12);faults(c1,c2);
    // type: 0 cooked Mode 1, 1 actual audio, 2 upstream texture as an isolated CD-DA reference
    check(argc==10,"input output kind start phase first second captureStart captureLength");
    string out=argv[2];int kind=stoi(argv[3]),phase=stoi(argv[5]);
    Track tr{stoi(argv[4]),stoi(argv[6]),stoi(argv[7]),kind!=0};
    int from=stoi(argv[8]),count=stoi(argv[9]);
    Bytes data=readFile(argv[1]);int stride=kind?2352:2048;
    int n=int(data.size()/stride);
    check(n>0&&n<30000&&n*stride==int(data.size())&&phase%4==0&&phase>=0&&phase<=20,"dimensions");
    Bytes raw(n*2352);
    if(kind) raw=data;else for(int i=0;i<n;i++) protect(&raw[i*2352],&data[i*2048],tr.start+i);
    Bytes encoded=circ(raw,phase,c1,c2),decoded(encoded.size()),sub;
    Channel link;
    for(int i=0;i<n+2;i++){
        auto words=subcode(tr,i);
        for(int f=0;f<98;f++){
            int pos=(i*98+f)*32;
            int received=link.transfer(words[f],&encoded[pos],&decoded[pos],i>=from&&i<from+count);
            if(i<n&&f>=2) sub.push_back(U(received));
        }
    }
    check(link.headers==(n+2)*98&&encoded==decoded,"channel roundtrip");
    auto back=inverse(decoded,phase,c1,c2);check(back==raw,"CIRC roundtrip");
    Bytes result(data.size());
    if(kind) result=back;else for(int i=0;i<n;i++) recover(&back[i*2352],&result[i*2048],tr.start+i);
    check(result==data,"payload roundtrip");save(out,result);save(out+".sub",sub);
    if(count>0){
        check(from>=0&&from+count<=n,"capture range");
        save(out+".levels",link.record);
        save(out+".f2",Bytes(decoded.begin()+from*98*32,decoded.begin()+(from+count)*98*32));
    }
    cout<<n<<" "<<link.headers<<" "<<link.samples<<" "<<link.peak<<endl;
    return 0;
}catch(const exception& e){cerr<<e.what()<<endl;return 1;}
