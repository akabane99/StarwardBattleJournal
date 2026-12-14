param([switch]$WithoutFix)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$scratch=Join-Path $repo ('.build/background-scroll-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
$sources=@(Get-ChildItem -LiteralPath (Join-Path $repo 'desktop/src') -Filter '*.cs' | ForEach-Object {$_.FullName})
if($WithoutFix){
 $file=Join-Path $repo 'desktop/src/Backgrounds.cs'
 $copy=Join-Path $scratch 'Backgrounds.cs'
 [IO.File]::WriteAllText($copy,[IO.File]::ReadAllText($file).Replace('HookBackdropScroll(control);','/* Regression baseline: scroll guard disabled. */'))
 $sources=@($sources | Where-Object {$_ -ne $file})+@($copy)
}
$exe=Join-Path $scratch 'BackgroundScrollChecks.exe'
& (Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe') /nologo /utf8output /target:exe /main:XzyBattleStats.BackgroundScrollChecks /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Management.dll ('/out:'+$exe) $sources (Join-Path $PSScriptRoot 'BackgroundScrollChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Fixed background test compilation failed'}
& $exe (Join-Path $repo 'android/assets/demo.json')
if($WithoutFix){if($LASTEXITCODE -eq 0){throw 'Regression test failed to detect disabled fix'};Write-Output 'PASS negative control: original strip-only repaint is rejected.'}
elseif($LASTEXITCODE -ne 0){throw 'Fixed background tests failed'}
Write-Output ('Evidence: '+$scratch)
