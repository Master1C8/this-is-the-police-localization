$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$root='C:\Program Files\GOG Galaxy\Games\This Is the Police'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$reg=@(Get-ChildItem 'HKLM:\SOFTWARE\WOW6432Node\GOG.com\Games' | ForEach-Object {Get-ItemProperty $_.PSPath} | Where-Object gameName -eq 'This Is the Police')
$reg | Select-Object gameName,path,ver,buildId | ConvertTo-Json | Set-Content "$out\installed-game.json"
Get-ChildItem "$root\Police_Data" | Select-Object Name,Length | ConvertTo-Json | Set-Content "$out\data-files.json"
Get-Content "$root\goggame-1513553405.info" | Set-Content "$out\goggame.info.json"
Get-PSDrive C | Select-Object Used,Free | ConvertTo-Json | Set-Content "$out\disk.json"
Get-Process GalaxyClient,Police -ErrorAction SilentlyContinue | Select-Object Name,Id,CPU | ConvertTo-Json | Set-Content "$out\processes.json"
