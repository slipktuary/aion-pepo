[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$version = '0.5.0'
$dist = Join-Path $root ('dist\' + $version + '-' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
if (Test-Path -LiteralPath $dist) { throw 'Build directory already exists' }
New-Item -ItemType Directory -Path $dist -Force | Out-Null

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (!(Test-Path -LiteralPath $csc)) { throw 'Windows .NET Framework C# compiler not found' }
$flags = @('/nologo', '/target:winexe', '/optimize+', "/win32icon:$root\assets\pepo.ico",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:Microsoft.CSharp.dll')

function Invoke-PepoTest([string]$file, [string[]]$arguments) {
    $proc = Start-Process -FilePath $file -ArgumentList $arguments -WorkingDirectory $dist -WindowStyle Hidden -PassThru -Wait
    if ($proc.ExitCode -ne 0) { throw "$file $arguments failed with exit code $($proc.ExitCode). See $dist" }
}

$app = Join-Path $dist 'AionPepo.exe'
$appSources = @(Get-ChildItem -LiteralPath "$root\src\App" -Filter '*.cs' -File | Sort-Object Name | Select-Object -ExpandProperty FullName)
& $csc @flags "/out:$app" @appSources
if ($LASTEXITCODE -ne 0) { throw 'App compilation failed' }
Invoke-PepoTest $app @('--test', '.')
$appHash = (Get-FileHash -LiteralPath $app -Algorithm SHA256).Hash

$template = Join-Path $root 'src\Installer\Setup.cs'
$generated = Join-Path $dist 'Setup.generated.cs'
$source = [IO.File]::ReadAllText($template).Replace('__APP_SHA256__', $appHash)
[IO.File]::WriteAllText($generated, $source, [Text.Encoding]::UTF8)
$installerSources = @(Get-ChildItem -LiteralPath "$root\src\Installer" -Filter '*.cs' -File |
    Where-Object Name -ne 'Setup.cs' | Sort-Object Name | Select-Object -ExpandProperty FullName)
$setup = Join-Path $dist 'AionPepo-Setup.exe'
& $csc @flags "/out:$setup" "/resource:$app,AionPepo.exe" $generated @installerSources
if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed' }
Invoke-PepoTest $setup @('--verify')
foreach ($exe in @($app, $setup)) {
    if ([Diagnostics.FileVersionInfo]::GetVersionInfo($exe).ProductVersion -ne $version) { throw "Unexpected version in $exe" }
}
$setupHash = (Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash
$sum = Join-Path $dist 'SHA256SUMS.txt'
@("$setupHash  AionPepo-Setup.exe", "$appHash  AionPepo.exe") | Set-Content -LiteralPath $sum -Encoding ASCII
$zip = Join-Path $dist "AionPepo-$version-Windows.zip"
$files = @($setup, $app, $sum, "$root\README.md", "$root\LICENSE", "$root\assets", "$root\src", "$root\build.ps1")
Compress-Archive -LiteralPath $files -DestinationPath $zip -CompressionLevel Optimal
$zipHash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
"$zipHash  $(Split-Path -Leaf $zip)" | Set-Content -LiteralPath "$zip.sha256" -Encoding ASCII
Write-Output 'PASS build, app tests, embedded payload and product versions'
Write-Output $zip
Write-Output $zipHash
