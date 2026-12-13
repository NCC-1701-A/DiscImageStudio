param([ValidateSet('WPF','WinUI')][string]$Edition, [string]$Phase)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, WindowsBase, System.Drawing
Add-Type -TypeDefinition @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class InstallerProbe {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, int flags);
    [DllImport("msi.dll",CharSet=CharSet.Unicode)] public static extern uint MsiEnumRelatedProducts(string upgrade, uint reserved, uint index, StringBuilder product);
}
'@
$env:DISCIMAGESTUDIO_SYSTEM_LANGUAGE='en-US'
$proof = (Resolve-Path proof).Path
$win = $Edition -eq 'WinUI'
if ($win) {
    $folder = 'Disc Image Studio (WinUI)'
    $name = 'DiscImageStudio.WinUI'
    $version = '10.1.20'
    $previous = '10.1.19'
    $upgrade = '{E49DCE46-6935-4E28-976B-9ECB1ED7140C}'
    $code = '{08AAF154-965A-469F-964D-A14F530BC57F}'
    $appHash = '9fa3746098b7043f0f0a96e522c04a6725464b78bdadde0cddfa865ae3f98324'
} else {
    $folder = 'Disc Image Studio'
    $name = 'DiscImageStudio'
    $version = '11.1.9'
    $previous = '11.1.8'
    $upgrade = '{E60A7740-6D50-4D8D-B05A-44D251BD7196}'
    $code = '{A4EF97D3-5432-4E91-90C9-D5F6A36CBE33}'
    $appHash = '74a7eaa3db1f2c2af5cac47895511c846eb52d044339d35fc6e4af7e2e24e429'
}
$reg = "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$name"
$directory = Join-Path $env:ProgramFiles $folder
$exe = Join-Path $directory "$name.exe"
$desktop = "$env:PUBLIC\Desktop\$folder.lnk"
$menu = "$env:ProgramData\Microsoft\Windows\Start Menu\Programs"
if (!$win) { $menu = Join-Path $menu $folder }
$shortcut = Join-Path $menu "$folder.lnk"
$setup = (Get-ChildItem "setup/*$version*Setup.exe").FullName
$old = (Get-ChildItem "old/*$previous*Setup.exe").FullName
$projectdir = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'DiscImageStudio Projects'
New-Item -ItemType Directory -Force $projectdir | Out-Null
$project = Join-Path $projectdir 'Validation.discproj'
if ($Phase -eq 'Clean') { Copy-Item -LiteralPath 'input/share/from-wpf.discproj' -Destination $project }
$original = (Get-FileHash 'input/share/from-wpf.discproj').Hash
function Record-Result([string]$line) {
    Write-Host $line
    Add-Content -Path "$proof/result.txt" -Value $line -Encoding UTF8
}
function Get-ProductCodes {
    for($i=0; $i -lt 100; $i++){
        $s = [Text.StringBuilder]::new(39)
        $rc = [InstallerProbe]::MsiEnumRelatedProducts($upgrade,0,$i,$s)
        if($rc -eq 259) {return}
        if($rc -ne 0){throw "MSI query failed: $rc"}
        $s.ToString()
    }
}
function Save-Window($window, $stage) {
    $b = $window.Current.BoundingRectangle
    $bmp = [Drawing.Bitmap]::new([int]$b.Width,[int]$b.Height)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $dc = $g.GetHdc()
    try { [void][InstallerProbe]::PrintWindow([IntPtr]$window.Current.NativeWindowHandle,$dc,2) }
    finally { $g.ReleaseHdc($dc); $g.Dispose() }
    $bmp.Save("$proof/$stage.png",[Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}
function Find-Control($window,[string]$id) {
    $condition = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty,$id)
    $window.FindFirst([Windows.Automation.TreeScope]::Descendants,$condition)
}
function Invoke-Wizard([string]$file,[string]$stage,[bool]$remove) {
    $buttonId = if ($remove) {'Next'} else {'Install'}
    $proc = Start-Process -FilePath $file -PassThru
    $processName = [IO.Path]::GetFileNameWithoutExtension($file)
    $deadline = (Get-Date).AddSeconds(50)
    $button = $null
    do {
        Start-Sleep -Milliseconds 450
        foreach ($p in @(Get-Process -Name $processName -ErrorAction SilentlyContinue)) {
            if ($p.MainWindowHandle -eq [IntPtr]::Zero) {continue}
            $window = [Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
            if (!$window) {continue}
            $button = Find-Control $window $buttonId
            if ($button) { $proc=$p; break }
        }
    } until ($button -or (Get-Date) -gt $deadline)
    if (!$button) { throw "$stage could not find $buttonId in $processName" }
    # The UI process can be a relocated child. Retain a real process handle before closing it.
    $proc = [Diagnostics.Process]::GetProcessById($proc.Id)
    [void]$proc.Handle
    if ($remove) {
        $keep = Find-Control $window 'KeepData'
        if (!$keep.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected) {throw 'Keep data not selected'}
    } else {
        $check = Find-Control $window 'DesktopShortcut'
        $toggle = $check.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
        if ($toggle.Current.ToggleState -ne 'On') {
            if ($stage -eq 'upgrade') {throw 'Lost previous desktop preference'}
            $toggle.Toggle()
        }
    }
    Start-Sleep -Milliseconds 600
    Save-Window $window "$stage-start"
    Record-Result "$stage $($button.Current.Name) $file"
    $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    $deadline = (Get-Date).AddSeconds(150)
    do {
        Start-Sleep -Milliseconds 600
        $button = Find-Control $window $buttonId
        if ($button.Current.IsEnabled -and $button.Current.Name -eq 'Finish') {break}
        if ($button.Current.IsEnabled -and (Get-Date) -gt $deadline.AddSeconds(-135)) {break}
    } until ((Get-Date) -gt $deadline)
    Start-Sleep -Milliseconds 800
    Save-Window $window "$stage-end"
    $status = Find-Control $window 'Status'
    Record-Result "$stage $($button.Current.Name) $($status.Current.Name)"
    if (!$button.Current.IsEnabled -or $button.Current.Name -ne 'Finish') {throw "$stage did not finish"}
    $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
    if (!$proc.WaitForExit(30000)) {throw "$stage did not exit"}
    if ($proc.ExitCode -ne 0) {throw "$stage exit $($proc.ExitCode)"}
    Record-Result "$stage exit $($proc.ExitCode)"
}
function Confirm-Project {
    if ((Get-FileHash $project).Hash -ne $original) {throw 'Project changed'}
}
function Confirm-Installed([string]$expected,[string]$stage) {
    $arp = Get-ItemProperty $reg
    $products = @(Get-ProductCodes)
    if ($products.Count -ne 1) {throw "Unexpected products: $products"}
    if ($arp.DisplayVersion -ne $expected -or $arp.InstallLocation.TrimEnd('\') -ne $directory) {throw "Wrong Apps entry: $($arp.DisplayVersion) $($arp.InstallLocation)"}
    if ((Get-Item $exe).VersionInfo.FileVersion -ne "$expected.0") {throw 'Wrong program version'}
    if (!(Test-Path $arp.UninstallString.Trim('"'))) {throw 'Uninstaller missing'}
    foreach ($link in $desktop,$shortcut) {
        if (!(Test-Path $link)) {throw "Missing shortcut: $link"}
        if ((New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath -ne $exe) {throw "Incorrect shortcut target: $link"}
    }
    Confirm-Project
    Record-Result "$stage $expected $products $exe shortcuts OK project unchanged"
    if ($expected -eq $version) {
        if ($products[0] -ne $code -or (Get-FileHash $exe).Hash -ne $appHash) {throw 'Installed payload or product mismatch'}
        if ($win) {
            $smoke = "$proof\$stage-smoke"
            $params = @('--ui-smoke',$smoke)
        } else {
            $image = "$proof\$stage-design.png"
            $params = @('ui-snapshot','--output',$image,'--tab','1','--project',('"'+$project+'"'),'--width','1024','--height','768','--theme','dark','--language','zh-CN')
        }
        $p = Start-Process -FilePath $exe -ArgumentList $params -PassThru
        if (!$p.WaitForExit(180000)) {throw "$stage app timeout"}
        if ($p.ExitCode) {throw "Installed app error $($p.ExitCode)"}
        if ($win) {
            $result = Get-Content "$smoke/smoke.json" -Raw | ConvertFrom-Json
            if ($result.result -ne 'passed') {throw $result.error}
            Record-Result "WinUI smoke passed $($result.checks.Count) checks"
        } elseif (!(Test-Path $image)) {throw 'WPF failed to render'}
        Record-Result "$stage launched $appHash"
    }
}
function Confirm-Removed([string]$stage) {
    if (@(Get-ProductCodes).Count -ne 0) {throw 'MSI still registered'}
    foreach($item in $reg,$exe,$desktop,$shortcut) {
        if (Test-Path $item) {throw "Leftover $item"}
    }
    if ((Test-Path $directory) -and (Get-ChildItem $directory -Recurse -File -Force)) {throw "Orphan files under $directory"}
    Confirm-Project
    Record-Result "$stage MSI, files, Apps entry and shortcuts absent; project unchanged"
}
if ($Phase -eq 'Clean') {
Record-Result "$Edition $version $((Get-FileHash $setup).Hash) project $original"
Confirm-Removed 'initial'
Invoke-Wizard $setup 'clean' $false
Confirm-Installed $version 'clean'
}
if ($Phase -eq 'RemoveClean') {
Invoke-Wizard (Get-ItemProperty $reg).UninstallString.Trim('"') 'uninstall-clean' $true
Confirm-Removed 'uninstall-clean'
}
if ($Phase -eq 'Previous') {
Invoke-Wizard $old 'previous' $false
Confirm-Installed $previous 'previous'
}
if ($Phase -eq 'Upgrade') {
$previousProduct = @(Get-ProductCodes)[0]
Invoke-Wizard $setup 'upgrade' $false
Confirm-Installed $version 'upgrade'
if ($previousProduct -eq $code -or (Test-Path "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$previousProduct")) {throw 'Previous version still registered'}
}
if ($Phase -eq 'RemoveUpgrade') {
Invoke-Wizard (Get-ItemProperty $reg).UninstallString.Trim('"') 'uninstall-upgrade' $true
Confirm-Removed 'uninstall-upgrade'
Record-Result "PASS $previous to $version"
}
