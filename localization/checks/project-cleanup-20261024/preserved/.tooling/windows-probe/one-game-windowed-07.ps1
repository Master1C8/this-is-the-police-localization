$ErrorActionPreference='Stop'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$observed=Get-Content "$out\after-window-loss-05.json" -Raw|ConvertFrom-Json
$first=Get-Content "$out\fast-game-process-04.json" -Raw|ConvertFrom-Json
$steps=@()
foreach($expected in $observed.games){
 $p=Get-Process -Id $expected.pid -ErrorAction SilentlyContinue
 if(!$p){$steps+=@{pid=$expected.pid;state='already-exited'};continue}
 if($p.Path -ne $expected.path -or $p.StartTime.ToUniversalTime().ToString('o') -ne $expected.startedUtc -or $p.Path -ne $first.path){throw 'A process identity changed; preserve it'}
 Stop-Process -InputObject $p;$p.WaitForExit()
 $steps+=@{pid=$expected.pid;path=$expected.path;startedUtc=$expected.startedUtc;state='stopped-verified-test-copy'}
 ConvertTo-Json -InputObject $steps -Depth 5|Set-Content "$out\duplicate-cleanup-07-progress.json"
}
if(Get-Process Police -ErrorAction SilentlyContinue){throw 'Another game is running; preserve it'}
$dest=Split-Path $first.path;$default=Join-Path $dest 'Police_Data\output_log.txt'
if(Test-Path $default){
 $f=Get-Item -LiteralPath $default
 if($f.CreationTimeUtc -lt [DateTime]::Parse('2026-10-23T17:52:17Z').ToUniversalTime() -or $f.Length -gt 20000000){throw 'Unexpected log identity; preserve it'}
 $text=[IO.File]::ReadAllText($default)
 if(!$text.Contains('Initialize engine version: 5.4.5f1') -or !$text.Contains('VNR_FONT locale=1023')){throw 'Unexpected log contents; preserve it'}
 $sha=(Get-FileHash -LiteralPath $default -Algorithm SHA256).Hash.ToLowerInvariant()
 $target="$out\windows-proxy-extra-launch-06.log"
 if(Test-Path $target){throw 'Preserve existing evidence'}
 Move-Item -LiteralPath $default -Destination $target
 if((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -ne $sha){throw 'Moved log differs'}
 $steps+=@{path=$default;state='task-created-default-log-moved-to-evidence';sha256=$sha;createdUtc=$f.CreationTimeUtc.ToString('o')}
}
ConvertTo-Json -InputObject $steps -Depth 5|Set-Content "$out\duplicate-cleanup-07.json"
$log=Join-Path (Split-Path $dest) 'game-windowed-07.log'
$argsText='-logFile "'+$log+'" -screen-fullscreen 0 -screen-width 1280 -screen-height 720'
$p=Start-Process -FilePath $first.path -ArgumentList $argsText -WorkingDirectory $dest -PassThru
@{pid=$p.Id;path=$first.path;startedUtc=$p.StartTime.ToUniversalTime().ToString('o');arguments=$argsText;log=$log;boundary='Single verified task-owned game process in windowed mode; no proxy getApp relaunches.'}|ConvertTo-Json|Set-Content "$out\windowed-game-process-07.json"
