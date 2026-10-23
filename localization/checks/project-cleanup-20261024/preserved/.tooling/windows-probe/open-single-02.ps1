$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$repo='\\Mac\Home\Desktop\This is police'
$dir=Join-Path $env:TEMP 'VnrPoliceSingle-02'
if(Test-Path $dir){throw 'Preserve earlier extracted package and reconcile its process'}

New-Item $dir -ItemType Directory | Out-Null
$zip=Join-Path $dir 'package.zip'
Copy-Item "$repo\dist\1.0.1\windows-single-language\This Is the Police Languages.zip" $zip
$hash=(Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
if($hash -ne 'a053ea24c2277f8472b0b802afed5457cab6e71bde9068c238da8f20411db779'){throw 'Downloaded package hash differs'}
Expand-Archive -LiteralPath $zip -DestinationPath $dir
$app=Join-Path $dir 'This Is the Police Languages\Police Translation Installer.exe'
$exeHash=(Get-FileHash $app -Algorithm SHA256).Hash.ToLowerInvariant()
if($exeHash -ne 'b9326b64186ef3dc977b155f9105f27e49770ab836d2977f3bd69a169ddaa476'){throw 'Extracted executable differs'}
@{path=$app;archiveSha256=$hash;executableSha256=$exeHash;extractedUtc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json | Set-Content "$repo\.tooling\windows-probe\single-extracted-02.json"
if(Get-Process 'Police Translation Installer' -ErrorAction SilentlyContinue){throw 'An installer is already open; preserve it'}
$p=Start-Process -FilePath $app -WorkingDirectory (Split-Path $app) -PassThru
@{pid=$p.Id;path=$app;startedUtc=$p.StartTime.ToUniversalTime().ToString('o');executableSha256=$exeHash;archiveSha256=$hash}|ConvertTo-Json|Set-Content "$repo\.tooling\windows-probe\single-installer-process-02.json"
