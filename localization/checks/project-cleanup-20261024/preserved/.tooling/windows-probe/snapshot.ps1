$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$roots=@('C:\Program Files\GOG Galaxy\Games','C:\Program Files (x86)\GOG Galaxy\Games','C:\GOG Games')
$games=@(foreach($r in $roots){if(Test-Path $r){Get-ChildItem $r -Directory}})
$games.FullName | Set-Content "$out\games.txt"
$root=$games | Where-Object Name -match 'Police' | Select-Object -First 1
if(!$root){throw 'Police folder not yet present'}
Get-ChildItem $root.FullName | Select-Object Name,Length | ConvertTo-Json | Set-Content "$out\files.json"
