param([string]$PublicWeekFile)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$scratch=Join-Path $repo ('.build/weekly-tests-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repo 'desktop/assets/avatars') -Destination $scratch -Recurse
Copy-Item -LiteralPath (Join-Path $repo 'desktop/assets/weekly') -Destination $scratch -Recurse
$sources=Get-ChildItem -LiteralPath (Join-Path $repo 'desktop/src') -Filter '*.cs' | ForEach-Object {$_.FullName}
$exe=Join-Path $scratch 'WeeklyChecks.exe'
& (Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe') /nologo /utf8output /target:exe /main:XzyBattleStats.WeeklyChecks /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Management.dll ('/out:'+$exe) $sources (Join-Path $PSScriptRoot 'WeeklyChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Weekly test compilation failed.'}
if($PublicWeekFile){& $exe (Join-Path $repo 'android/assets/demo.json') $PublicWeekFile}else{& $exe (Join-Path $repo 'android/assets/demo.json')}
if($LASTEXITCODE -ne 0){throw 'Weekly tests failed.'}
Write-Output ('Evidence: '+$scratch)
