$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if(-not(Test-Path -LiteralPath $compiler)){$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319/csc.exe'}
$testRoot=Join-Path $repo ('.build/account-tests-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $testRoot | Out-Null
Copy-Item -LiteralPath (Join-Path $repo 'desktop/assets/avatars') -Destination (Join-Path $testRoot 'avatars') -Recurse
$sources=Get-ChildItem -LiteralPath (Join-Path $repo 'desktop/src') -Filter '*.cs' | ForEach-Object {$_.FullName}
$exe=Join-Path $testRoot 'AccountChecks.exe'
& $compiler /nologo /target:exe /main:XzyBattleStats.AccountChecks /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Management.dll ('/out:'+$exe) $sources (Join-Path $PSScriptRoot 'AccountChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Account test compilation failed.'}
& $exe (Join-Path $repo 'android/assets/demo.json') (Join-Path $testRoot 'overview.png') (Join-Path $testRoot 'settings.png')
if($LASTEXITCODE -ne 0){throw 'Account tests failed.'}
