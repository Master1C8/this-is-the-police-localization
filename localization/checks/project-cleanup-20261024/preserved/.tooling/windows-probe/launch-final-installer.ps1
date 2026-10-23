$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$repo='\\Mac\Home\Desktop\This is police'
$dir=Join-Path $env:TEMP 'VnrPolicePackage-04'
if(Test-Path $dir){throw 'Preserve earlier extracted package and reconcile its process'}
if(Get-Process 'Police Translation Installer' -ErrorAction SilentlyContinue){throw 'An installer is already open'}
New-Item $dir -ItemType Directory | Out-Null
$zip=Join-Path $dir 'package.zip'
Copy-Item "$repo\dist\1.0.0\windows\This Is the Police Languages.zip" $zip
$hash=(Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
if($hash -ne 'f2efbcce2034787b7f894fd3c419a220dfa5cfbc5af807ef80a4f0cb391ebc10'){throw 'Downloaded package hash differs'}
Expand-Archive -LiteralPath $zip -DestinationPath $dir
$app=Join-Path $dir 'This Is the Police Languages\Police Translation Installer.exe'
$exeHash=(Get-FileHash $app -Algorithm SHA256).Hash.ToLowerInvariant()
if($exeHash -ne '88efac937ce3325a9f2d144d1b5246dd3cd436c0e16bc573af9cc0d9ba294b29'){throw 'Extracted executable differs'}
$p=Start-Process -FilePath $app -WorkingDirectory (Split-Path $app) -PassThru
@{pid=$p.Id;startedUtc=$p.StartTime.ToUniversalTime().ToString('o');path=$app;archiveSha256=$hash;executableSha256=$exeHash;user=[Security.Principal.WindowsIdentity]::GetCurrent().Name} | ConvertTo-Json | Set-Content "$repo\.tooling\windows-probe\final-installer-process.json"
