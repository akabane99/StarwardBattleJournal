$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$scratch=Join-Path $repo ('.build/help-center-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $scratch | Out-Null
$sources=Get-ChildItem -LiteralPath (Join-Path $repo 'desktop/src') -Filter '*.cs' | ForEach-Object {$_.FullName}
$exe=Join-Path $scratch 'HelpCenterChecks.exe'
& $compiler /nologo /target:exe /main:XzyBattleStats.HelpCenterChecks /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Management.dll ('/out:'+$exe) $sources (Join-Path $PSScriptRoot 'HelpCenterChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Help center test compilation failed.'}
& $exe (Join-Path $repo 'android/assets/demo.json')
if($LASTEXITCODE -ne 0){throw 'Help center tests failed.'}
