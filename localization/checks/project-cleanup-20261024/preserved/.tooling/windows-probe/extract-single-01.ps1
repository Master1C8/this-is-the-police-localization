$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$repo='\\Mac\Home\Desktop\This is police'
$dir=Join-Path $env:TEMP 'VnrPoliceSingle-01'
if(Test-Path $dir){throw 'Preserve earlier extracted package and reconcile its process'}

New-Item $dir -ItemType Directory | Out-Null
$zip=Join-Path $dir 'package.zip'
Copy-Item "$repo\dist\1.0.1\windows\This Is the Police Languages.zip" $zip
$hash=(Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
if($hash -ne 'f21a9fd874e61e8c63f4bc6d4bde21a76a312542a3664573dc25f96f19c47774'){throw 'Downloaded package hash differs'}
Expand-Archive -LiteralPath $zip -DestinationPath $dir
$app=Join-Path $dir 'This Is the Police Languages\Police Translation Installer.exe'
$exeHash=(Get-FileHash $app -Algorithm SHA256).Hash.ToLowerInvariant()
if($exeHash -ne 'cffb26144f6ae32344c6c0a27e15add3b6eb0ed7090f1744cc85788aa2a6165d'){throw 'Extracted executable differs'}
@{path=$app;archiveSha256=$hash;executableSha256=$exeHash;extractedUtc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json | Set-Content "$repo\.tooling\windows-probe\single-extracted-01.json"
