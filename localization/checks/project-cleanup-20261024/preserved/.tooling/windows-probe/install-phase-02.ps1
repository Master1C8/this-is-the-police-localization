$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$parent='C:\Users\antonkrutov\AppData\Local\VNRevival\ThisIsThePolice'
$folders=@(Get-ChildItem $parent -Directory -ErrorAction SilentlyContinue | Where-Object Name -Like 'Game*')
$folders+=Get-Item 'C:\Program Files\GOG Galaxy\Games\This Is the Police'
$result=@(foreach($dir in $folders){$files=@(Get-ChildItem $dir.FullName -Recurse -File -Force);@{name=$dir.Name;files=$files.Count;bytes=($files | Measure-Object Length -Sum).Sum}})
@{folders=$result;processes=@(Get-Process powershell -ErrorAction SilentlyContinue | Select-Object Id,CPU,StartTime)} | ConvertTo-Json -Depth 6 | Set-Content '\\Mac\Home\Desktop\This is police\.tooling\windows-probe\install-phase-02.json'
