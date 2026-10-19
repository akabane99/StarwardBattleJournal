$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$scratch=Join-Path $repo ('.build/background-crop-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $scratch | Out-Null
$sources=Get-ChildItem -LiteralPath (Join-Path $repo 'desktop/src') -Filter '*.cs' | ForEach-Object {$_.FullName}
$exe=Join-Path $scratch 'BackgroundCropChecks.exe'
& $compiler /nologo /target:exe /main:XzyBattleStats.BackgroundCropChecks /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Management.dll ('/out:'+$exe) $sources (Join-Path $PSScriptRoot 'BackgroundCropChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Background crop compilation failed.'}
& $exe
if($LASTEXITCODE -ne 0){throw 'Background crop tests failed.'}
