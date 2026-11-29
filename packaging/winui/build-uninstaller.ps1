# Builds DiscImageStudio.WinUI.Uninstall.exe (.NET Framework 4.8, like the WPF uninstaller) with
# the SDK's Roslyn compiler. The scanner/deleter backend is the WPF installer's original
# assembly, byte for byte (checked against its recorded SHA256).
param([Parameter(Mandatory)] [string] $Output)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$repo = Resolve-Path (Join-Path $here '../..')
$backend = Join-Path $here 'uninstaller/backend/DiscImageStudio.Uninstall.Backend'
$expected = (Get-Content "$backend.sha256").Trim()
if ((Get-FileHash $backend -Algorithm SHA256).Hash -ne $expected.ToUpperInvariant()) { throw 'backend assembly hash mismatch' }

$refs = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
if (-not (Test-Path "$refs\mscorlib.dll")) {
    $package = Join-Path $env:RUNNER_TEMP 'net48refs'
    Invoke-WebRequest 'https://www.nuget.org/api/v2/package/Microsoft.NETFramework.ReferenceAssemblies.net48/1.0.3' -OutFile "$package.zip"
    Expand-Archive "$package.zip" $package -Force
    $refs = Join-Path $package 'build/.NETFramework/v4.8'
}
$dotnet = (Get-Command dotnet).Source
$sdkVersion = (& $dotnet --version).Trim()
$csc = Join-Path (Split-Path $dotnet) "sdk/$sdkVersion/Roslyn/bincore/csc.dll"
$names = 'mscorlib', 'System', 'System.Core', 'System.Xml', 'System.Xaml', 'WindowsBase', 'PresentationCore',
    'PresentationFramework', 'UIAutomationTypes', 'System.Windows.Forms', 'System.Drawing'
$arguments = @('/nologo', '/noconfig', '/nostdlib+', '/codepage:65001', '/target:winexe', '/platform:x64',
    '/optimize+', '/deterministic+', "/win32icon:$repo/src/DiscImageStudio.App/Assets/DiscImageStudio.ico", "/out:$Output")
$arguments += $names | ForEach-Object { "/r:$refs\$_.dll" }
$arguments += "/resource:$here/uninstaller/Uninstall.xaml,DiscImageStudio.Uninstall.Layout"
$arguments += "/resource:$backend,DiscImageStudio.Uninstall.Backend"
$arguments += "/resource:$repo/packaging/setup/InstallerStyles.xaml,DiscImageStudio.Installer.Styles"
$arguments += "/resource:$repo/src/DiscImageStudio.App/Assets/DiscImageStudio-256.png,DiscImageStudio.Setup.Icon"
$arguments += "$here/uninstaller/Uninstall.cs", "$here/uninstaller/UninstallBackend.cs", "$here/uninstaller/WinUiProduct.cs",
    "$repo/packaging/setup/InstallerTheme.cs"
& $dotnet $csc @arguments
if ($LASTEXITCODE) { throw 'uninstaller compile failed' }
