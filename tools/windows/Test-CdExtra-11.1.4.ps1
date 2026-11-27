# Disc Image Studio 11.1.4 实机测试：一张 CD-R 验证曲间停顿、SAO、CD-TEXT 与图案区段。
# 用法：双击同目录的“运行 11.1.4 测试.cmd”，或在 PowerShell 中运行：
#   powershell -ExecutionPolicy Bypass -File Test-CdExtra-11.1.4.ps1 [-Step prepare|verify] [-Drive E:]
# 只读光盘、不写盘；刻录由你在软件里完成。结果保存在桌面的“DIS-11.1.4-测试”文件夹。
param(
    [ValidateSet('all', 'prepare', 'verify')] [string] $Step = 'all',
    [string] $Drive = ''
)

$ErrorActionPreference = 'Stop'
$Version = '11.1.4'
$Work = Join-Path ([Environment]::GetFolderPath('Desktop')) "DIS-$Version-测试"
$Report = New-Object System.Collections.Generic.List[string]
$Failures = 0

function Say([string] $text, [string] $color = 'Gray') { Write-Host $text -ForegroundColor $color }
function Add-Line([string] $text) { $Report.Add($text) | Out-Null; Say $text }
function Pass([string] $text) { Add-Line "[通过] $text" ; }
function Fail([string] $text) { $script:Failures++; $Report.Add("[失败] $text") | Out-Null; Say "[失败] $text" 'Red' }
function Info([string] $text) { Add-Line "       $text" }

Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

public static class DisTest
{
    // ---- test material -------------------------------------------------------------------
    // 44.1 kHz, 16-bit stereo. Lengths are whole CD sectors (588 frames), so the app adds no
    // padding: tracks 1 and 2 are one continuous tone split in two, any gap is audible.
    public static void WriteTone(string path, double frequency, int sectors, long phaseStartFrame, double fadeOutSeconds)
    {
        int frames = sectors * 588;
        using (var file = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (var w = new BinaryWriter(file))
        {
            int bytes = frames * 4;
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)2);
            w.Write(44100); w.Write(44100 * 4); w.Write((short)4); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
            int fade = (int)(fadeOutSeconds * 44100);
            for (int i = 0; i < frames; i++)
            {
                double gain = 0.3;
                if (fade > 0 && i > frames - fade) gain *= (frames - i) / (double)fade;
                short v = (short)(Math.Sin(2 * Math.PI * frequency * (phaseStartFrame + i) / 44100.0) * 32767 * gain);
                w.Write(v); w.Write(v);
            }
        }
    }

    public static void WritePicture(string path, string text)
    {
        using (var bmp = new System.Drawing.Bitmap(1200, 1200))
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            g.Clear(System.Drawing.Color.White);
            using (var pen = new System.Drawing.Pen(System.Drawing.Color.Black, 40))
            {
                for (int r = 100; r < 600; r += 120) g.DrawEllipse(pen, 600 - r, 600 - r, 2 * r, 2 * r);
                g.DrawLine(pen, 0, 600, 1200, 600);
                g.DrawLine(pen, 600, 0, 600, 1200);
            }
            using (var font = new System.Drawing.Font("Arial", 90, System.Drawing.FontStyle.Bold))
                g.DrawString(text, font, System.Drawing.Brushes.Black, 150, 980);
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    // ---- reading the disc ----------------------------------------------------------------
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sa, uint mode, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(SafeFileHandle h, uint code, byte[] input, int inSize, byte[] output, int outSize, out int returned, IntPtr overlapped);

    const uint IOCTL_CDROM_READ_TOC_EX = 0x24054;

    static byte[] ReadToc(string drive, byte format, bool msf)
    {
        using (SafeFileHandle h = CreateFile(@"\\.\" + drive.TrimEnd('\\'), 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
        {
            if (h.IsInvalid) throw new IOException("无法打开光驱 " + drive + "（错误 " + Marshal.GetLastWin32Error() + "）");
            byte[] input = new byte[4];
            input[0] = (byte)(format | (msf ? 0x80 : 0));
            input[1] = (byte)(format == 5 ? 0 : 1); // CD-TEXT needs 0; TOC and full TOC start at track/session 1
            byte[] output = new byte[65536];
            int got;
            if (!DeviceIoControl(h, IOCTL_CDROM_READ_TOC_EX, input, 4, output, output.Length, out got, IntPtr.Zero))
                throw new IOException("读取 TOC（格式 " + format + "）失败，错误 " + Marshal.GetLastWin32Error());
            byte[] result = new byte[got];
            Array.Copy(output, result, got);
            return result;
        }
    }

    // Format 0 with LBA addresses: every track of every session, then the final lead-out.
    public static List<long[]> Tracks(string drive)
    {
        byte[] toc = ReadToc(drive, 0, false);
        var list = new List<long[]>();
        int length = (toc[0] << 8 | toc[1]) + 2;
        for (int o = 4; o + 8 <= Math.Min(length, toc.Length); o += 8)
        {
            int control = toc[o + 1] >> 4;
            int number = toc[o + 2];
            long lba = (long)(toc[o + 4] << 24 | toc[o + 5] << 16 | toc[o + 6] << 8 | toc[o + 7]);
            list.Add(new long[] { number, lba, control });
        }
        return list;
    }

    // Format 2 (full TOC, MSF): one A0/A1/A2 set per session; returns session -> lead-out LBA.
    public static List<long[]> Sessions(string drive)
    {
        byte[] toc = ReadToc(drive, 2, true);
        var list = new List<long[]>();
        int length = (toc[0] << 8 | toc[1]) + 2;
        for (int o = 4; o + 11 <= Math.Min(length, toc.Length); o += 11)
        {
            if (toc[o + 3] == 0xA2)
                list.Add(new long[] { toc[o], (toc[o + 8] * 60L + toc[o + 9]) * 75 + toc[o + 10] - 150 });
        }
        return list;
    }

    // Format 5: CD-TEXT packs. Returns pack type 0x80 (titles) and 0x81 (performers) of block 0
    // as "type|track|text" lines; empty when the disc has no CD-TEXT.
    public static List<string> CdText(string drive)
    {
        var result = new List<string>();
        byte[] data;
        try { data = ReadToc(drive, 5, false); }
        catch (IOException) { return result; }
        if (data.Length < 4 + 18) return result;
        foreach (int type in new[] { 0x80, 0x81 })
        {
            var bytes = new List<byte>();
            int firstTrack = -1;
            for (int o = 4; o + 18 <= data.Length; o += 18)
            {
                if (data[o] != type || ((data[o + 3] >> 4) & 7) != 0) continue;
                if (firstTrack < 0) firstTrack = data[o + 1] & 0x7F;
                for (int i = 4; i < 16; i++) bytes.Add(data[o + i]);
            }
            int track = firstTrack;
            var current = new List<byte>();
            string previous = "";
            foreach (byte b in bytes)
            {
                if (b != 0) { current.Add(b); continue; }
                string text = Encoding.GetEncoding(28591).GetString(current.ToArray());
                if (text == "\t") text = previous;
                if (track >= 0 && track <= 99) result.Add(type.ToString("X2") + "|" + track + "|" + text);
                previous = text; current.Clear(); track++;
            }
        }
        return result;
    }
}
'@ -ReferencedAssemblies System.Drawing

function Get-InstalledVersion {
    foreach ($view in 'Registry64', 'Registry32') {
        try {
            $base = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', $view)
            $key = $base.OpenSubKey('Software\DiscImageStudio')
            if ($key) {
                $dir = $key.GetValue('InstallDir')
                if ($dir) {
                    $exe = Join-Path $dir 'DiscImageStudio.exe'
                    if (Test-Path $exe) { return @{ Path = $exe; Version = (Get-Item $exe).VersionInfo.ProductVersion } }
                }
            }
        } catch { }
    }
    return $null
}

function Invoke-Prepare {
    New-Item -ItemType Directory -Force -Path $Work | Out-Null
    $music = Join-Path $Work '音乐'
    New-Item -ItemType Directory -Force -Path $music | Out-Null
    Say "生成测试音乐和图案到 $Work …" 'Cyan'
    # 1500 sectors = 20 s. Track 2 continues track 1's sine without a phase jump.
    [DisTest]::WriteTone((Join-Path $music '01 Seamless A.wav'), 440, 1500, 0, 0)
    [DisTest]::WriteTone((Join-Path $music '02 Seamless B.wav'), 440, 1500, 1500 * 588, 1.0)
    [DisTest]::WriteTone((Join-Path $music '03 After Five.wav'), 660, 1125, 0, 1.0)
    [DisTest]::WritePicture((Join-Path $Work 'picture.png'), "DIS $Version")

    $installed = Get-InstalledVersion
    if ($installed) { Say "已安装的 Disc Image Studio：$($installed.Version)（$($installed.Path)）" }
    else { Say '没有在注册表里找到已安装的 Disc Image Studio，请先安装 11.1.4。' 'Yellow' }

    Say ''
    Say '请在 Disc Image Studio 中按顺序操作（需要一张空白 CD-R）：' 'Cyan'
    Say "  1. 新建 CD 工程，在“设计”页导入 $Work\picture.png。"
    Say '  2. 打开“导出”页，点“CD Extra 刻录包”。'
    Say "  3. 点“添加音乐…”，选中 $music 里的 3 个 WAV，再点“按文件名排序”。"
    Say '  4. 列表中第 2 首右侧“前停顿”填 0，第 3 首填 5。'
    Say '  5. 勾选“写入 CD-TEXT（专辑、曲名、艺术家）”（曲名默认取文件名，别改）。'
    Say "  6. 点“准备刻录包…”，保存位置选 $Work（软件会在里面新建子文件夹）。"
    Say '  7. 选刻录机后点“刻录此包…”。刻完后把盘留在光驱里（弹出了就再放回去）。'
    Say '  8. 打开“设置 → 清理”，看一眼刚才的刻录包是否在列表里（不要删除）。'
    Say ''
}

function Get-Package {
    $manifest = Get-ChildItem -Path $Work -Recurse -Filter 'package.cdextra.json' -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (-not $manifest) { return $null }
    return @{ Directory = $manifest.DirectoryName; Json = (Get-Content -Raw -Encoding UTF8 $manifest.FullName | ConvertFrom-Json) }
}

function Find-Drive {
    if ($Drive) { return $Drive.TrimEnd('\') }
    $drives = @(Get-CimInstance Win32_CDROMDrive | Where-Object { $_.MediaLoaded } | ForEach-Object { $_.Drive })
    if ($drives.Count -eq 1) { return $drives[0] }
    if ($drives.Count -gt 1) { return (Read-Host "有多个光驱有盘（$($drives -join '、')），请输入要检查的盘符，如 E:").TrimEnd('\') }
    return $null
}

function Ask([string] $question) {
    while ($true) {
        $answer = (Read-Host "$question（y=是 / n=否 / s=没法测）").Trim().ToLower()
        if ($answer -in 'y', 'n', 's') { return $answer }
    }
}

function Invoke-Verify {
    Add-Line "Disc Image Studio $Version 实机测试报告  $(Get-Date -Format 'yyyy-MM-dd HH:mm')"
    Add-Line "Windows：$((Get-CimInstance Win32_OperatingSystem).Caption) $([Environment]::OSVersion.Version)"
    $installed = Get-InstalledVersion
    if ($installed -and $installed.Version -like "$Version*") { Pass "已安装版本 $($installed.Version)" }
    elseif ($installed) { Fail "已安装版本是 $($installed.Version)，不是 $Version" }
    else { Fail '没有找到已安装的 Disc Image Studio' }

    $package = Get-Package
    if (-not $package) { Fail "在 $Work 里没有找到刻录包（package.cdextra.json）"; return }
    Info "刻录包：$($package.Directory)"
    $tracks = @($package.Json.Tracks)
    $sectors = @($tracks | ForEach-Object { [long]$_.Sectors })
    $gaps = @(for ($i = 1; $i -lt $tracks.Count; $i++) { if ($null -ne $tracks[$i].GapBefore) { [long]$tracks[$i].GapBefore } else { 152 } })
    Info "刻录包曲目扇区：$($sectors -join ', ')；设定的曲间停顿（扇区，75 = 1 秒）：$($gaps -join ', ')"
    if ($tracks.Count -eq 3 -and $gaps[0] -eq 0 -and $gaps[1] -eq 375) { Pass '刻录包记录了每首的停顿（0 秒、5 秒）' }
    else { Fail '刻录包里的曲目或停顿不是测试要求的 3 首、0 秒、5 秒（请检查第 4 步）' }
    if ($package.Json.CdText) { Pass '刻录包带 CD-TEXT' } else { Fail '刻录包没有 CD-TEXT（第 5 步没勾选？）' }

    $index = Join-Path $env:LOCALAPPDATA 'DiscImageStudio\CDExtra\packages.json'
    $recorded = @()
    if (Test-Path $index) { $recorded = @((Get-Content -Raw -Encoding UTF8 $index | ConvertFrom-Json) | ForEach-Object { $_ }) }
    if ($recorded -contains $package.Directory) {
        Pass '刻录包已记录到 packages.json（设置 → 清理 会列出它）'
    } else { Fail "packages.json 里没有这个刻录包（$index）" }

    $letter = Find-Drive
    if (-not $letter) { Fail '没有找到放着光盘的光驱；可用 -Drive E: 指定'; return }
    Info "读取光驱 $letter 的 TOC …"
    $toc = [DisTest]::Tracks($letter)
    foreach ($t in $toc) { Info ("TOC：轨 {0}  LBA {1}  {2}" -f $t[0], $t[1], $(if ($t[2] -band 4) { '数据' } else { '音频' })) }
    $audio = @($toc | Where-Object { $_[0] -ne 0xAA -and -not ($_[2] -band 4) })
    $data = @($toc | Where-Object { $_[0] -ne 0xAA -and ($_[2] -band 4) })
    if ($audio.Count -eq 3 -and $data.Count -eq 1) { Pass '盘上有 3 条音轨和 1 条数据轨（图案区段）' }
    else { Fail "音轨 $($audio.Count) 条、数据轨 $($data.Count) 条，应为 3 和 1" }

    if ($audio.Count -eq 3 -and $sectors.Count -eq 3) {
        if ($audio[0][1] -eq 0) { Pass '第 1 首从 LBA 0 开始' } else { Fail "第 1 首起点 LBA $($audio[0][1])，应为 0" }
        $g1 = $audio[1][1] - $audio[0][1] - $sectors[0]
        $g2 = $audio[2][1] - $audio[1][1] - $sectors[1]
        Info "实测停顿：第 1→2 首 $g1 扇区（$([math]::Round($g1 / 75, 2)) 秒），第 2→3 首 $g2 扇区（$([math]::Round($g2 / 75, 2)) 秒）"
        if ($g1 -eq $gaps[0] -and $g2 -eq $gaps[1]) { Pass '音轨位置与设定的停顿完全一致（按 SAO 写入）' }
        elseif ($g1 -eq 152 -and $g2 -eq 152) { Fail '两处停顿都是 152 扇区：按 TAO 默认停顿写入了（光驱不支持 SAO 时选了“改用 2 秒继续”？）' }
        else { Fail "停顿与设定（$($gaps -join ', ')）不一致" }
    }

    try {
        $sessions = [DisTest]::Sessions($letter)
        Info ("区段：" + (($sessions | ForEach-Object { "第 $($_[0]) 区段导出区 LBA $($_[1])" }) -join '；'))
        if ($sessions.Count -eq 2) { Pass '盘上有 2 个区段' } else { Fail "盘上有 $($sessions.Count) 个区段，应为 2" }
        if ($audio.Count -eq 3 -and $sessions.Count -ge 1) {
            $expected = $audio[2][1] + $sectors[2] + 2
            if ($sessions[0][1] -eq $expected) { Pass "第 1 区段导出区紧跟最后一首后 2 个扇区（LBA $expected）" }
            else { Fail "第 1 区段导出区 LBA $($sessions[0][1])，预计 $expected" }
        }
    } catch { Fail "读取完整 TOC 失败：$($_.Exception.Message)" }

    $text = [DisTest]::CdText($letter)
    if ($text.Count -eq 0) { Fail '盘上读不到 CD-TEXT（有的光驱不支持读取，可用 foobar2000/EAC 再看）' }
    else {
        foreach ($line in $text) { $p = $line.Split('|'); Info ("CD-TEXT {0}  轨 {1}：{2}" -f $(if ($p[0] -eq '80') { '标题' } else { '艺术家' }), $p[1], $p[2]) }
        $want = @($package.Json.CdText.Tracks | ForEach-Object { $_.Title })
        $got = @(for ($i = 1; $i -le 3; $i++) { ($text | Where-Object { $_ -like "80|$i|*" } | Select-Object -First 1) -replace '^80\|\d+\|', '' })
        if (($want -join '|') -eq ($got -join '|')) { Pass "CD-TEXT 曲名与刻录包一致：$($got -join ' / ')" }
        else { Fail "CD-TEXT 曲名不一致：盘上 $($got -join ' / ')，刻录包 $($want -join ' / ')" }
    }

    Say ''
    Say '最后请试听（CD 机或电脑播放器，电脑上建议用 foobar2000 并关掉“淡入淡出/交叉淡化”）：' 'Cyan'
    $answers = [ordered]@{
        '第 1 首播到第 2 首时声音连续、没有停顿或咔哒声' = Ask '第 1→2 首是否无缝'
        '第 2 首结束后安静约 5 秒才开始第 3 首（音更高）' = Ask '第 2→3 首是否约 5 秒停顿'
        'CD 机或播放器显示了曲名（01 Seamless A 等）' = Ask '是否显示 CD-TEXT 曲名'
        '盘面上能看到同心圆和十字图案' = Ask '盘面图案是否可见'
        '设置 → 清理 里列出了这个刻录包' = Ask '清理页是否列出了刻录包'
    }
    foreach ($item in $answers.GetEnumerator()) {
        switch ($item.Value) {
            'y' { Pass "试听/目测：$($item.Key)" }
            'n' { Fail "试听/目测：$($item.Key)" }
            default { Info "未测：$($item.Key)" }
        }
    }
}

function Save-Results {
    New-Item -ItemType Directory -Force -Path $Work | Out-Null
    $out = Join-Path $Work '结果'
    if (Test-Path $out) { Remove-Item -Recurse -Force $out }
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    Add-Line ''
    Add-Line $(if ($Failures -eq 0) { '结论：全部通过' } else { "结论：$Failures 项失败" })
    $Report | Set-Content -Encoding UTF8 (Join-Path $out '报告.txt')
    $logs = Join-Path $env:LOCALAPPDATA 'DiscImageStudio\CDExtra\Logs'
    if (Test-Path $logs) {
        Get-ChildItem $logs -Filter *.log | Sort-Object LastWriteTime -Descending | Select-Object -First 5 |
            Copy-Item -Destination $out
    }
    $index = Join-Path $env:LOCALAPPDATA 'DiscImageStudio\CDExtra\packages.json'
    if (Test-Path $index) { Copy-Item $index $out }
    $package = Get-Package
    if ($package) { Copy-Item (Join-Path $package.Directory 'package.cdextra.json') $out }
    $zip = Join-Path ([Environment]::GetFolderPath('Desktop')) "DIS-$Version-测试结果.zip"
    if (Test-Path $zip) { Remove-Item -Force $zip }
    Compress-Archive -Path (Join-Path $out '*') -DestinationPath $zip
    Say ''
    Say "报告：$(Join-Path $out '报告.txt')" 'Cyan'
    Say "打包好的结果（含刻录日志）：$zip —— 把它发给我，或者把报告内容贴过来即可。" 'Cyan'
}

try {
    if ($Step -in 'all', 'prepare') { Invoke-Prepare }
    if ($Step -eq 'all') { Read-Host '刻录完成、盘在光驱里后按回车开始检查' | Out-Null }
    if ($Step -in 'all', 'verify') { Invoke-Verify; Save-Results }
} catch {
    Fail "脚本出错：$($_.Exception.Message)"
    Save-Results
}
Read-Host '按回车关闭' | Out-Null
