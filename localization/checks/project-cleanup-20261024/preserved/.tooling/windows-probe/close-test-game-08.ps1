$ErrorActionPreference='Stop'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$r=Get-Content "$out\windowed-game-process-07.json" -Raw|ConvertFrom-Json
$p=Get-Process -Id $r.pid -ErrorAction SilentlyContinue
$state='already-exited'
if($p){
 if($p.Path -ne $r.path -or $p.StartTime.ToUniversalTime().ToString('o') -ne $r.startedUtc){throw 'Game identity changed; preserve it'}
 Stop-Process -InputObject $p;$p.WaitForExit();$state='stopped-verified-test-game-after-evidence'
}
@{state=$state;pid=$r.pid;path=$r.path;startedUtc=$r.startedUtc;utc=[DateTime]::UtcNow.ToString('o');vmLifecycleChanged=$false}|ConvertTo-Json|Set-Content "$out\game-test-completion-08.json"
