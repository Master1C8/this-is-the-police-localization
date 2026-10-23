$ErrorActionPreference='Stop'
$repo='\\Mac\Home\Desktop\This is police'
$old=Get-Content "$repo\.tooling\windows-probe\final-installer-process.json" -Raw|ConvertFrom-Json
$worker=Get-CimInstance Win32_Process -Filter 'ProcessId=8656'
if($worker){
 if($worker.ParentProcessId -ne $old.pid -or !$worker.CommandLine.Contains('VnrPolicePackage-04')){throw 'Worker identity changed; preserve it'}
 $p=Get-Process -Id 8656
 $p.WaitForExit()
}
$p=Get-Process -Id $old.pid -ErrorAction SilentlyContinue
if($p){
 if($p.Path -ne $old.path -or $p.StartTime.ToUniversalTime().ToString('o') -ne $old.startedUtc){throw 'Installer identity changed; preserve it'}
 if(Get-CimInstance Win32_Process|Where-Object {$_.ParentProcessId -eq $old.pid -and $_.Name -eq 'powershell.exe'}){throw 'Another installation is still working'}
 Stop-Process -InputObject $p
}
$extract=Get-Content "$repo\.tooling\windows-probe\single-extracted-01.json" -Raw|ConvertFrom-Json
if((Get-FileHash -LiteralPath $extract.path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $extract.executableSha256){throw 'New packaged executable differs'}
$p=Start-Process -FilePath $extract.path -WorkingDirectory (Split-Path $extract.path) -PassThru
@{pid=$p.Id;path=$extract.path;startedUtc=$p.StartTime.ToUniversalTime().ToString('o');executableSha256=$extract.executableSha256} | ConvertTo-Json | Set-Content "$repo\.tooling\windows-probe\single-installer-process-01.json"
