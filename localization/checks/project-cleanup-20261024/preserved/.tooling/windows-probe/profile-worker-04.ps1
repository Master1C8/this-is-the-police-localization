$ErrorActionPreference='Stop'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$root='C:\Windows\Temp\vnr-police-owned-tests-04'
$w=[Diagnostics.Stopwatch]::StartNew()
& powershell.exe -NoLogo -NoProfile -NonInteractive -Command 'exit 0'
$startup=$w.Elapsed.TotalSeconds
$w.Restart()
& powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$out\profile-backend-04.ps1" -BaseDirectory "$root\fixture" -StatusFile "$root\profile.status" -GamePathFile "$root\profile.game" -GamePath 'C:\Windows\Temp\vnr-police-single-tests-03\source' -Destination "$root\owned-game" -Locale it
$code=$LASTEXITCODE;$elapsed=$w.Elapsed.TotalSeconds
$machines=@()
foreach($p in @((Get-Process -Id $PID).Path,"$env:windir\System32\WindowsPowerShell\v1.0\powershell.exe","$env:windir\Sysnative\WindowsPowerShell\v1.0\powershell.exe","$env:windir\SysWOW64\WindowsPowerShell\v1.0\powershell.exe")){
 if(Test-Path -LiteralPath $p){$b=[IO.File]::ReadAllBytes($p);$offset=[BitConverter]::ToInt32($b,60);$machines+=@{path=$p;machine=[BitConverter]::ToUInt16($b,$offset+4)}}
}
@{startupSeconds=$startup;profileSeconds=$elapsed;exit=$code;is64Bit=[Environment]::Is64BitProcess;machines=$machines}|ConvertTo-Json -Depth 6|Set-Content "$out\worker-profile-04.json"
Copy-Item 'C:\Windows\Temp\vnr-police-profile-04.log' "$out\backend-profile-04.log"
$r=Get-Content "$out\fast-game-process-04.json" -Raw|ConvertFrom-Json
$game=Get-Process -Id $r.pid -ErrorAction SilentlyContinue
@{utc=[DateTime]::UtcNow.ToString('o');gameAlive=($null -ne $game);path=$game.Path;logExists=(Test-Path $r.log)}|ConvertTo-Json|Set-Content "$out\game-state-04.json"
if(Test-Path $r.log){Copy-Item $r.log "$out\windows-game-04.log"}
