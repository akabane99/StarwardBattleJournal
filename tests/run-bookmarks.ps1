$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$scratch=Join-Path $repo ('.build/bookmarks-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $scratch | Out-Null
$sources=Get-ChildItem -LiteralPath (Join-Path $repo 'desktop/src') -Filter '*.cs' | ForEach-Object {$_.FullName}
$exe=Join-Path $scratch 'BookmarkChecks.exe'
& $compiler /nologo /target:exe /main:XzyBattleStats.BookmarkChecks /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Management.dll ('/out:'+$exe) $sources (Join-Path $PSScriptRoot 'BookmarkChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Bookmark test compilation failed.'}
$urls=Join-Path $scratch 'bookmark-urls.json'
& $exe (Join-Path $repo 'tools/official/官网导出助手.js') $urls
if($LASTEXITCODE -ne 0){throw 'Bookmark tests failed.'}
if($env:PLAYWRIGHT_MODULE_PATH){
 $env:PC_TEST_BOOKMARK_URLS=$urls
 & node (Join-Path $PSScriptRoot 'desktop-collection.cjs') bookmarks
 if($LASTEXITCODE -ne 0){throw 'Bookmark browser tests failed.'}
 & node (Join-Path $PSScriptRoot 'profile-storage.cjs') $exe $scratch
 if($LASTEXITCODE -ne 0){throw 'Profile storage browser tests failed.'}
}
