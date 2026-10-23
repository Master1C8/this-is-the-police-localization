$ErrorActionPreference='Stop'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$r=Get-Content "$out\fast-game-process-04.json" -Raw|ConvertFrom-Json
$games=@(Get-Process Police -ErrorAction SilentlyContinue|ForEach-Object{@{pid=$_.Id;path=$_.Path;startedUtc=$_.StartTime.ToUniversalTime().ToString('o')}})
$errors=@(Get-WinEvent -FilterHashtable @{LogName='Application';StartTime=[DateTime]::Parse($r.startedUtc).ToLocalTime()} -MaxEvents 100 -ErrorAction SilentlyContinue|Where-Object {$_.Message -match 'Police.exe'}|Select-Object TimeCreated,Id,ProviderName,Message)
@{utc=[DateTime]::UtcNow.ToString('o');games=$games;errors=$errors;defaultLogExists=(Test-Path (Join-Path (Split-Path $r.path) 'Police_Data\output_log.txt'))}|ConvertTo-Json -Depth 7|Set-Content "$out\after-window-loss-05.json"
if(Test-Path $r.log){Copy-Item $r.log "$out\windows-game-postexit-05.log"}
