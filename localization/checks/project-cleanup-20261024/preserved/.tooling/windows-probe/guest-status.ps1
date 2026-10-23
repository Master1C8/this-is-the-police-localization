$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$reg=@(Get-ChildItem 'HKLM:\SOFTWARE\WOW6432Node\GOG.com\Games' | ForEach-Object {Get-ItemProperty $_.PSPath} | Where-Object { $_.PSObject.Properties['gameName'] -and $_.gameName -eq 'This Is the Police'})
$reg | Select-Object gameName,path,ver,buildId | ConvertTo-Json | Set-Content "$out\gog-installed-status.json"
Get-CimInstance Win32_ComputerSystem | Select-Object UserName | ConvertTo-Json | Set-Content "$out\guest-user.json"
Get-ChildItem 'C:\ProgramData\GOG.com\Galaxy\logs' -File -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 5 Name,Length,LastWriteTime | ConvertTo-Json | Set-Content "$out\gog-logs.json"
Get-ChildItem 'C:\Program Files\GOG Galaxy\Games\This Is the Police' -Force | Select-Object Name,Length,LastWriteTime | ConvertTo-Json | Set-Content "$out\game-root-current.json"
