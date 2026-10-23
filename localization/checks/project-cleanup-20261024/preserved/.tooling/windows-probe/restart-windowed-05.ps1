$ErrorActionPreference='Stop'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$r=Get-Content "$out\fast-game-process-04.json" -Raw|ConvertFrom-Json
$p=Get-Process -Id $r.pid -ErrorAction Stop
if($p.Path -ne $r.path -or $p.StartTime.ToUniversalTime().ToString('o') -ne $r.startedUtc){throw 'Preserve process: task game identity changed'}
if(Test-Path $r.log){Copy-Item $r.log "$out\windows-game-fullscreen-04.log"}
Stop-Process -InputObject $p;$p.WaitForExit()
$root=Split-Path (Split-Path $r.path);$log=Join-Path $root 'game-windowed-05.log'
$argsText='-logFile "'+$log+'" -screen-fullscreen 0 -screen-width 1280 -screen-height 720'
$p=Start-Process -FilePath $r.path -ArgumentList $argsText -WorkingDirectory (Split-Path $r.path) -PassThru
@{pid=$p.Id;path=$r.path;startedUtc=$p.StartTime.ToUniversalTime().ToString('o');arguments=$argsText;log=$log;boundary='Same final installed game, restarted in fixed 1280x720 windowed mode for visible QA. Fullscreen attempt retained separately.'}|ConvertTo-Json|Set-Content "$out\windowed-game-process-05.json"
