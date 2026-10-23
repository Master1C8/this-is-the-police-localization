$ErrorActionPreference='Stop'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$r=Get-Content "$out\fast-game-process-04.json" -Raw|ConvertFrom-Json
$p=Get-Process -Id $r.pid -ErrorAction SilentlyContinue
$errors=@(Get-WinEvent -FilterHashtable @{LogName='Application';StartTime=[DateTime]::Parse($r.startedUtc).ToLocalTime().AddMinutes(-1)} -MaxEvents 50 -ErrorAction SilentlyContinue|Where-Object {$_.Message -match 'Police.exe'}|Select-Object TimeCreated,Id,ProviderName,Message)
@{utc=[DateTime]::UtcNow.ToString('o');alive=($null -ne $p);path=$p.Path;errors=$errors;logExists=(Test-Path $r.log)}|ConvertTo-Json -Depth 6|Set-Content "$out\game-errors-04.json"
if(Test-Path $r.log){Copy-Item $r.log "$out\windows-game-04.log"}
