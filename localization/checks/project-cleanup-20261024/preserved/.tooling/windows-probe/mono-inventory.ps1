$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$root='C:\Program Files\GOG Galaxy\Games\This Is the Police\Police_Data'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
Get-ChildItem "$root\Mono" -Recurse -File | Select-Object FullName,Length | ConvertTo-Json | Set-Content "$out\mono-files.json"
Copy-Item "$root\Mono\mono.dll" "$out\native-mono.dll"
Get-FileHash "$root\Mono\mono.dll" | Select-Object Hash | ConvertTo-Json | Set-Content "$out\native-mono-hash.json"
