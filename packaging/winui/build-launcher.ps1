# Builds the WinUI product's setup or uninstaller window (.NET Framework 4.8, like the WPF
# installer's) with the SDK's Roslyn compiler. The sources are copies of packaging/setup bound
# to the WinUI product; only the release identity is filled in here:
#   -Kind Uninstall -Output out/app/DiscImageStudio.WinUI.Uninstall.exe -Version 10.1.3
#   -Kind Setup -Output out/setup/....exe -Version 10.1.3 -ProductCode {GUID} -Msi out/msi/....msi
# The uninstaller's scanner/deleter backend is the WPF installer's original assembly, byte for
# byte (checked against its recorded SHA256).
param(
    [Parameter(Mandatory)] [ValidateSet('Setup', 'Uninstall')] [string] $Kind,
    [Parameter(Mandatory)] [string] $Output,
    [Parameter(Mandatory)] [string] $Version,
    [string] $ProductCode,
    [string] $Msi
)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$repo = (Resolve-Path (Join-Path $here '../..')).Path
$stage = Join-Path $env:RUNNER_TEMP "launcher-$Kind"
New-Item -ItemType Directory -Force $stage | Out-Null

function Versioned([string] $path) {
    $text = [IO.File]::ReadAllText($path)
    $text = [regex]::Replace($text, '(Assembly(?:File)?Version\(")[^"]+', "`${1}$Version.0")
    $target = Join-Path $stage (Split-Path $path -Leaf)
    [IO.File]::WriteAllText($target, $text, [Text.UTF8Encoding]::new($false))
    return $target
}

$resources = @(
    "$repo/packaging/setup/InstallerStyles.xaml,DiscImageStudio.Installer.Styles",
    "$repo/src/DiscImageStudio.App/Assets/DiscImageStudio-256.png,DiscImageStudio.Setup.Icon")
if ($Kind -eq 'Uninstall') {
    $backend = Join-Path $here 'uninstaller/backend/DiscImageStudio.Uninstall.Backend'
    $expected = (Get-Content "$backend.sha256").Trim()
    if ((Get-FileHash $backend -Algorithm SHA256).Hash -ne $expected.ToUpperInvariant()) { throw 'backend assembly hash mismatch' }
    $sources = @((Versioned "$here/uninstaller/Uninstall.cs"), "$here/uninstaller/UninstallBackend.cs", "$here/uninstaller/WinUiProduct.cs")
    $resources += "$here/uninstaller/Uninstall.xaml,DiscImageStudio.Uninstall.Layout", "$backend,DiscImageStudio.Uninstall.Backend"
} else {
    if ($ProductCode -notmatch '^\{[0-9A-F]{8}(-[0-9A-F]{4}){3}-[0-9A-F]{12}\}$') { throw 'ProductCode must be an upper-case {GUID}' }
    if (-not (Test-Path $Msi)) { throw "no MSI at $Msi" }
    $setup = Versioned "$here/setup/Setup.cs"
    $text = [IO.File]::ReadAllText($setup)
    $placeholder = 'internal const string ProductCode = "{00000000-0000-0000-0000-000000000000}";'
    if (-not $text.Contains($placeholder)) { throw 'ProductCode placeholder not found' }
    [IO.File]::WriteAllText($setup, $text.Replace($placeholder, "internal const string ProductCode = `"$ProductCode`";"), [Text.UTF8Encoding]::new($false))
    $sources = @($setup)
    $resources += "$((Resolve-Path $Msi).Path),DiscImageStudio.Setup.Payload", "$here/setup/Setup.xaml,DiscImageStudio.Setup.Layout"
}

$refs = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
if (-not (Test-Path "$refs\mscorlib.dll")) {
    $package = Join-Path $env:RUNNER_TEMP 'net48refs'
    if (-not (Test-Path $package)) {
        Invoke-WebRequest 'https://www.nuget.org/api/v2/package/Microsoft.NETFramework.ReferenceAssemblies.net48/1.0.3' -OutFile "$package.zip"
        Expand-Archive "$package.zip" $package -Force
    }
    $refs = Join-Path $package 'build/.NETFramework/v4.8'
}
$dotnet = (Get-Command dotnet).Source
$csc = Join-Path (Split-Path $dotnet) "sdk/$((& $dotnet --version).Trim())/Roslyn/bincore/csc.dll"
$names = 'mscorlib', 'System', 'System.Core', 'System.Xml', 'System.Xaml', 'WindowsBase', 'PresentationCore',
    'PresentationFramework', 'UIAutomationTypes', 'System.Windows.Forms', 'System.Drawing'
$arguments = @('/nologo', '/noconfig', '/nostdlib+', '/codepage:65001', '/target:winexe', '/platform:x64',
    '/optimize+', '/deterministic+', "/win32icon:$repo/src/DiscImageStudio.App/Assets/DiscImageStudio.ico", "/out:$Output")
$arguments += $names | ForEach-Object { "/r:$refs\$_.dll" }
$arguments += $resources | ForEach-Object { "/resource:$_" }
$arguments += $sources + "$repo/packaging/setup/InstallerTheme.cs"
& $dotnet $csc @arguments
if ($LASTEXITCODE) { throw "$Kind compile failed" }
"{0}: {1:N1} MB" -f (Split-Path $Output -Leaf), ((Get-Item $Output).Length / 1MB)
