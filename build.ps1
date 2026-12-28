[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$version='0.4.1'
$dist=Join-Path $root ('dist\'+$version+'-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
if(Test-Path -LiteralPath $dist){throw 'Build already exists'}
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(-not(Test-Path -LiteralPath $csc)){$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'}
if(-not(Test-Path -LiteralPath $csc)){throw 'Windows .NET Framework C# compiler not found'}
function Invoke-CheckedProcess($file,$arguments,$cwd){
  $p=Start-Process -FilePath $file -ArgumentList $arguments -WorkingDirectory $cwd -WindowStyle Hidden -PassThru -Wait
  if($p.ExitCode -ne 0){throw "$file exited $($p.ExitCode)"}
}
$app=Join-Path $dist 'AionPepo.exe'
$source=Join-Path $root 'src\App\Program.cs'
$template=Join-Path $root 'src\Installer\Setup.cs'
function Compile-App([string[]]$flags){& $csc /nologo /target:winexe /optimize+ "/out:$app" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll @flags $source;if($LASTEXITCODE -ne 0){throw 'App compilation failed'}}
Compile-App @()
Invoke-CheckedProcess $app @('--self-test','preview.png') $dist
Compile-App @("/win32icon:$dist\pepo.ico")
Invoke-CheckedProcess $app @('--self-test','preview.png') $dist
$appHash=(Get-FileHash -LiteralPath $app).Hash
$cursorHash=(Get-FileHash -LiteralPath "$dist\red-dot.cur").Hash
$setupSource=[IO.File]::ReadAllText($template).Replace('__APP_SHA256__',$appHash).Replace('__CURSOR_SHA256__',$cursorHash)
$generated=Join-Path $dist 'Setup.generated.cs'
[IO.File]::WriteAllText($generated,$setupSource,[Text.UTF8Encoding]::new($true))
$setup=Join-Path $dist 'AionPepo-Setup.exe'
$readme=Join-Path $root 'README.md'
& $csc /nologo /target:winexe /optimize+ "/win32icon:$dist\pepo.ico" "/out:$setup" /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll "/resource:$app,AionPepo.exe" "/resource:$dist\red-dot.cur,red-dot.cur" "/resource:$readme,README.md" "/resource:$source,Program.cs" $generated
if($LASTEXITCODE -ne 0){throw 'Installer compilation failed'}
Invoke-CheckedProcess $setup '--verify' $dist
$setupHash=(Get-FileHash -LiteralPath $setup).Hash
$sum=Join-Path $dist 'SHA256SUMS.txt'
@("$setupHash  AionPepo-Setup.exe","$appHash  AionPepo.exe","$cursorHash  red-dot.cur")|Set-Content -LiteralPath $sum -Encoding ASCII
$zip=Join-Path $dist "AionPepo-$version-Windows.zip"
$files=@($setup,$sum,$readme,$source,$template)
if(Test-Path -LiteralPath (Join-Path $root 'LICENSE')){$files+=(Join-Path $root 'LICENSE')}
Compress-Archive -LiteralPath $files -DestinationPath $zip
Write-Output "PASS: build, app self-test and installer verification"
Write-Output $zip
Get-FileHash -LiteralPath $zip
