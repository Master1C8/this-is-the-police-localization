$ProgressPreference='SilentlyContinue'
Get-ChildItem 'HKLM:\SOFTWARE\WOW6432Node\GOG.com\Games' -ErrorAction SilentlyContinue | ForEach-Object {Get-ItemProperty $_.PSPath} | Select-Object gameName,path
Get-ChildItem C:\,D:\ -Directory | Select-Object FullName
