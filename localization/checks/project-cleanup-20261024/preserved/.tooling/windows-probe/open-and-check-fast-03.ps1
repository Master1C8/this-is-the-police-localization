$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$repo='\\Mac\Home\Desktop\This is police'
$dir=Join-Path $env:TEMP 'VnrPoliceFast-03'
if(Test-Path $dir){throw 'Preserve earlier extracted package and reconcile its process'}

New-Item $dir -ItemType Directory | Out-Null
$zip=Join-Path $dir 'package.zip'
Copy-Item "$repo\dist\1.0.1\windows-optimized\This Is the Police Languages.zip" $zip
$hash=(Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
if($hash -ne '2681ad8883d4ca4603916fb2cc9dd34b2a3aae4b1a26fe84e0416a2c7a15d40a'){throw 'Downloaded package hash differs'}
Expand-Archive -LiteralPath $zip -DestinationPath $dir
$app=Join-Path $dir 'This Is the Police Languages\Police Translation Installer.exe'
$exeHash=(Get-FileHash $app -Algorithm SHA256).Hash.ToLowerInvariant()
if($exeHash -ne '400092008827fc6dd5246b1e3761ac208e869b551a816c59a625b8b43f96397f'){throw 'Extracted executable differs'}
@{path=$app;archiveSha256=$hash;executableSha256=$exeHash;extractedUtc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json | Set-Content "$repo\.tooling\windows-probe\fast-extracted-03.json"
$old=Get-Content "$repo\.tooling\windows-probe\single-installer-process-02.json" -Raw|ConvertFrom-Json
$previous=Get-Process -Id $old.pid -ErrorAction SilentlyContinue
if($previous){
 if($previous.Path -ne $old.path -or $previous.StartTime.ToUniversalTime().ToString('o') -ne $old.startedUtc){throw 'Prior task installer identity changed'}
 if(Get-CimInstance Win32_Process|Where-Object {$_.ParentProcessId -eq $old.pid -and $_.Name -eq 'powershell.exe'}){throw 'Prior installer is still working; preserve it'}
 Stop-Process -InputObject $previous
}
if(Get-Process 'Police Translation Installer' -ErrorAction SilentlyContinue){throw 'Another installer is open; preserve it'}
$p=Start-Process -FilePath $app -WorkingDirectory (Split-Path $app) -PassThru
@{pid=$p.Id;path=$app;startedUtc=$p.StartTime.ToUniversalTime().ToString('o');executableSha256=$exeHash;archiveSha256=$hash}|ConvertTo-Json|Set-Content "$repo\.tooling\windows-probe\fast-installer-process-03.json"
$package=Split-Path $app;$out="$repo\.tooling\windows-probe"
$backend=Join-Path $package 'Resources\install.ps1'
if((Get-FileHash $backend -Algorithm SHA256).Hash.ToLowerInvariant() -ne 'aa2f3c478aed131590a80e24b1d7d51f7efaa50970e8ab4a8bdf003e5311176e'){throw 'Final packaged backend differs'}
if(Get-Process Police -ErrorAction SilentlyContinue){throw 'A game is running; preserve it'}
$watch=[Diagnostics.Stopwatch]::StartNew();$start=[DateTime]::UtcNow.ToString('o')
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $backend -BaseDirectory $package -StatusFile "$out\fast-real-03.status" -GamePathFile "$out\fast-real-03.game" -Locale he
$code=$LASTEXITCODE;$watch.Stop()
@{exit=$code;startedUtc=$start;elapsedSeconds=$watch.Elapsed.TotalSeconds;finishedUtc=[DateTime]::UtcNow.ToString('o');status=[IO.File]::ReadAllText("$out\fast-real-03.status");backendSha256=(Get-FileHash $backend -Algorithm SHA256).Hash.ToLowerInvariant();package=$package}|ConvertTo-Json|Set-Content "$out\fast-real-03.json"
if($code -ne 0){throw 'Final packaged backend failed'}
$dest=Join-Path $env:LOCALAPPDATA 'VNRevival\ThisIsThePolice\Game'
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$repo\scripts\inspect-windows-installation.ps1" -Package $package -Destination $dest -InstallerReceipt "$out\fast-installer-process-03.json" -Output "$out\fast-inspection-03.json"
exit $LASTEXITCODE
