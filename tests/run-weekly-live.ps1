$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$scratch=Join-Path $repo ('.build/weekly-live-native-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
$exe=Join-Path $scratch 'WeeklyLiveChecks.exe'
$sources=Get-ChildItem -LiteralPath (Join-Path $repo 'desktop/src') -Filter '*.cs' | ForEach-Object {$_.FullName}
& (Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe') /nologo /utf8output /target:exe /main:XzyBattleStats.WeeklyLiveChecks /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Management.dll ('/out:'+$exe) $sources (Join-Path $PSScriptRoot 'WeeklyLiveChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Native live smoke compilation failed.'}
& $exe
if($LASTEXITCODE -ne 0){throw 'Native public API smoke failed.'}
Write-Output ('Evidence: '+$scratch)
