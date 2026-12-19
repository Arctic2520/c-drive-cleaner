# Rebuilds the CDriveCleaner desktop executable with the in-box .NET Framework
# compiler (no SDK required). Run from any directory:
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$framework = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { throw "C# compiler not found: $csc" }

$references = @(
    (Join-Path $framework 'System.dll'),
    (Join-Path $framework 'System.Core.dll'),
    (Join-Path $framework 'System.Xaml.dll'),
    (Join-Path $framework 'System.Web.Extensions.dll'),
    (Join-Path $framework 'System.Web.dll'),
    (Join-Path $framework 'System.Xml.dll'),
    (Join-Path $framework 'WPF\WindowsBase.dll'),
    (Join-Path $framework 'WPF\PresentationCore.dll'),
    (Join-Path $framework 'WPF\PresentationFramework.dll')
)
foreach ($r in $references) { if (-not (Test-Path -LiteralPath $r)) { throw "Reference assembly missing: $r" } }

$exe = Join-Path $root 'C盘清理.exe'
$ico = Join-Path $root 'CDriveCleaner.ico'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
if ($sources.Count -eq 0) { throw 'No C# sources found.' }

$rsp = Join-Path $root 'src\build.rsp'
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('/nologo')
$lines.Add('/target:winexe')
$lines.Add('/optimize+')
$lines.Add('/codepage:65001')
$lines.Add('/main:CDriveCleaner.Program')
$lines.Add('/out:"' + $exe + '"')
$lines.Add('/win32icon:"' + $ico + '"')
$lines.Add('/resource:"' + (Join-Path $root 'src\MainWindow.xaml') + '",MainWindow.xaml')
foreach ($r in $references) { $lines.Add('/r:"' + $r + '"') }
foreach ($s in $sources) { $lines.Add('"' + $s + '"') }
[IO.File]::WriteAllLines($rsp, $lines, (New-Object System.Text.UTF8Encoding($false)))

& $csc ('@' + $rsp)
if ($LASTEXITCODE -ne 0) { throw "Compilation failed (exit $LASTEXITCODE)." }
if (-not (Test-Path -LiteralPath $exe)) { throw "Executable was not produced: $exe" }
Write-Output ("Built: " + $exe + " (" + [math]::Round((Get-Item -LiteralPath $exe).Length / 1KB, 1) + " KB)")
