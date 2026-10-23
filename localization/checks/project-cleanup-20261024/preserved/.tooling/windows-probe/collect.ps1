$ErrorActionPreference='Stop'
$root='C:\Program Files\GOG Galaxy\Games\This Is the Police'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
Get-ChildItem 'C:\Program Files\GOG Galaxy\Games' | Select-Object FullName | Out-String | Set-Content "$out\games.txt"
if(Test-Path $root){Get-ChildItem $root | Select-Object Name,Length | ConvertTo-Json | Set-Content "$out\files.json"}
