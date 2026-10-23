$ErrorActionPreference='Stop'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$root='C:\Users\antonkrutov\AppData\Local\VNRevival\ThisIsThePolice'
@{utc=[DateTime]::UtcNow.ToString('o');processes=@(Get-CimInstance Win32_Process|Where-Object {$_.Name -in @('Police.exe','Police Translation Installer.exe')}|Select-Object ProcessId,ParentProcessId,Name,CreationDate,ReadTransferCount,WriteTransferCount,ExecutablePath);logExists=(Test-Path "$root\game.log")}|ConvertTo-Json -Depth 5|Set-Content "$out\launch-state-01.json"
if(Test-Path "$root\game.log"){Copy-Item "$root\game.log" "$out\windows-game-01.log"}
