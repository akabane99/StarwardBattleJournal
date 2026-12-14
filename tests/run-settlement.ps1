$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$scratch=Join-Path $repo ('.build/settlement-tests-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repo 'desktop/assets/avatars') -Destination $scratch -Recurse
$sources=Get-ChildItem -LiteralPath (Join-Path $repo 'desktop/src') -Filter '*.cs' | ForEach-Object {$_.FullName}
$exe=Join-Path $scratch 'SettlementChecks.exe'
& (Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe') /nologo /utf8output /target:exe /main:XzyBattleStats.SettlementChecks /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Management.dll ('/out:'+$exe) $sources (Join-Path $PSScriptRoot 'SettlementChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Settlement test compilation failed.'}
& $exe (Join-Path $repo 'android/assets/demo.json')
if($LASTEXITCODE -ne 0){throw 'Settlement tests failed.'}
Write-Output ('Evidence: '+$scratch)
