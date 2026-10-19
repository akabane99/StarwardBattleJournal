$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$testRoot=Join-Path $repo ('.build/opacity-tests-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $testRoot | Out-Null
foreach($dir in @('avatars','backgrounds')){Copy-Item -LiteralPath (Join-Path $repo ('desktop/assets/'+$dir)) -Destination (Join-Path $testRoot $dir) -Recurse}
$sources=Get-ChildItem -LiteralPath (Join-Path $repo 'desktop/src') -Filter '*.cs' | ForEach-Object {$_.FullName}
$exe=Join-Path $testRoot 'TransparencyChecks.exe'
& $compiler /nologo /target:exe /main:XzyBattleStats.TransparencyChecks /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Management.dll ('/out:'+$exe) $sources (Join-Path $PSScriptRoot 'TransparencyChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Transparency test compilation failed.'}
& $exe (Join-Path $repo 'android/assets/demo.json')
if($LASTEXITCODE -ne 0){throw 'Transparency tests failed.'}
