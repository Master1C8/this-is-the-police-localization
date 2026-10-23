$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$repo='\\Mac\Home\Desktop\This is police'
$dir=Join-Path $env:TEMP 'VnrPoliceFast-04'
if(Test-Path $dir){throw 'Preserve earlier extracted package and reconcile its process'}

New-Item $dir -ItemType Directory | Out-Null
$zip=Join-Path $dir 'package.zip'
Copy-Item "$repo\dist\1.0.2\windows\This Is the Police Languages.zip" $zip
$hash=(Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
if($hash -ne '38b1a346f82f09a401b623e90f383b2b3953a34b756690faeb237e03589a6320'){throw 'Downloaded package hash differs'}
Expand-Archive -LiteralPath $zip -DestinationPath $dir
$app=Join-Path $dir 'This Is the Police Languages\Police Translation Installer.exe'
$exeHash=(Get-FileHash $app -Algorithm SHA256).Hash.ToLowerInvariant()
if($exeHash -ne 'edf5bc619b8f5e0d8ebbb2c5a097f994045246f25865535c1584cdc16cf5f06b'){throw 'Extracted executable differs'}
@{path=$app;archiveSha256=$hash;executableSha256=$exeHash;extractedUtc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json | Set-Content "$repo\.tooling\windows-probe\fast-extracted-04.json"
$out="$repo\.tooling\windows-probe";$package=Split-Path $app
if(Get-Process 'Police Translation Installer','Police' -ErrorAction SilentlyContinue){throw 'An installer or game is already open; preserve it'}
$backend=Join-Path $package 'Resources\install.ps1'
if((Get-FileHash $backend -Algorithm SHA256).Hash.ToLowerInvariant() -ne '4b27b81c80c822752f03ca0909760f3b4d96a09f1f85ac75d987a11fd7cccfb2'){throw 'Final backend differs'}
$dest=Join-Path $env:LOCALAPPDATA 'VNRevival\ThisIsThePolice\Game'
$saveRoots=@((Join-Path $env:USERPROFILE 'AppData\LocalLow\Weappy'),(Join-Path $env:USERPROFILE 'AppData\LocalLow\Weappy Studio'))
function Saves(){ $x=@{};foreach($r in $saveRoots){if(Test-Path $r){Get-ChildItem $r -Recurse -File -Force|ForEach-Object{$x[$_.FullName]=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}}};return $x }
$before=Saves;$fileId=(& fsutil.exe file queryfileid (Join-Path $dest 'Police.exe')|Out-String)
if($LASTEXITCODE -ne 0){throw 'Cannot identify existing owned executable'}
$results=@()
foreach($test in @(@{name='migrate-and-select-ru';locale='ru'},@{name='repeat-ru';locale='ru'},@{name='switch-he';locale='he'})){
 $prior=(Get-FileHash (Join-Path $dest '.vnr-ownership.json') -Algorithm SHA256).Hash
 $status="$out\fast-04-$($test.name).status";$game="$out\fast-04-$($test.name).game"
 $w=[Diagnostics.Stopwatch]::StartNew();$start=[DateTime]::UtcNow.ToString('o')
 & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $backend -BaseDirectory $package -StatusFile $status -GamePathFile $game -Locale $test.locale
 $code=$LASTEXITCODE;$w.Stop();$current=(Get-FileHash (Join-Path $dest '.vnr-ownership.json') -Algorithm SHA256).Hash
 $results+=@{name=$test.name;locale=$test.locale;exit=$code;seconds=$w.Elapsed.TotalSeconds;startedUtc=$start;finishedUtc=[DateTime]::UtcNow.ToString('o');status=[IO.File]::ReadAllText($status);ownershipUnchanged=($prior -eq $current)}
 ConvertTo-Json -InputObject $results -Depth 6|Set-Content "$out\fast-04-progress.json"
 if($code -ne 0){throw 'Real final backend failed'}
 if($test.name -eq 'repeat-ru' -and $prior -ne $current){throw 'Repeat changed ownership'}
}
$after=Saves;$same=$before.Count -eq $after.Count;foreach($k in $before.Keys){if($before[$k] -ne $after[$k]){$same=$false}}
$sameId=((& fsutil.exe file queryfileid (Join-Path $dest 'Police.exe')|Out-String) -eq $fileId)
if(!$same -or !$sameId){throw 'Preservation check failed'}
@{status='passed';package=$package;backendSha256=(Get-FileHash $backend -Algorithm SHA256).Hash.ToLowerInvariant();results=$results;unchangedExecutableFileIdentity=$sameId;savesUnchanged=$same;saveFileCount=$before.Count}|ConvertTo-Json -Depth 7|Set-Content "$out\fast-real-04.json"
$p=Start-Process -FilePath $app -WorkingDirectory $package -PassThru
@{pid=$p.Id;path=$app;startedUtc=$p.StartTime.ToUniversalTime().ToString('o');archiveSha256=$hash;executableSha256=$exeHash}|ConvertTo-Json|Set-Content "$out\fast-installer-process-04.json"
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$repo\scripts\inspect-windows-installation.ps1" -Package $package -Destination $dest -InstallerReceipt "$out\fast-installer-process-04.json" -Output "$out\fast-inspection-04.json"
if($LASTEXITCODE -ne 0){throw 'Final installed files differ'}
if(Get-Process Police -ErrorAction SilentlyContinue){throw 'A game is already running'}
$exe=Join-Path $dest 'Police.exe';$log=Join-Path (Split-Path $dest) 'game.log'
$p=Start-Process -FilePath $exe -ArgumentList ('-logFile "'+$log+'"') -WorkingDirectory $dest -PassThru
@{pid=$p.Id;path=$exe;startedUtc=$p.StartTime.ToUniversalTime().ToString('o');log=$log;boundary='Direct launch of the actual installed game with the same executable, arguments and working directory as the native shell; not a substitute for a successful native button click.'}|ConvertTo-Json|Set-Content "$out\fast-game-process-04.json"
