param([Parameter(Mandatory=$true)][string]$Package,[Parameter(Mandatory=$true)][string]$Destination,[Parameter(Mandatory=$true)][string]$Output,[string]$InstallerReceipt='')
$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
function Hash([string]$p){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
$owned=Get-Content -LiteralPath (Join-Path $Destination '.vnr-ownership.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$locale=[IO.File]::ReadAllText((Join-Path $Destination 'selected-locale.txt'))
if($locale -ne $owned.siteLocale){throw 'Installed selection and ownership disagree'}
$payload=Join-Path $Package 'Resources\ModPayload';$catalog=Get-Content -LiteralPath (Join-Path $payload 'catalog.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$catalogHash=Hash (Join-Path $payload 'catalog.json')
if($catalogHash -ne $owned.catalogSha256){throw 'Installed catalog differs'}
$language=@($catalog.languages | Where-Object siteLocale -eq $locale)
if($language.Count -ne 1){throw 'Unknown installed locale'}
$manifest=Get-Content -LiteralPath (Join-Path $payload $language[0].manifest) -Raw -Encoding UTF8 | ConvertFrom-Json
$checks=@(foreach($entry in $manifest.entries){$actual=Hash (Join-Path $Destination $entry.path);if($actual -ne $entry.outputSha256){throw ('Installed output differs: '+$entry.path)};@{path=$entry.path;sha256=$actual}})
if(Test-Path -LiteralPath (Join-Path $Destination 'VNRevivalLanguages')){throw 'Unselected language library remains installed'}
foreach($license in $manifest.licenseFiles.PSObject.Properties){if((Hash (Join-Path $Destination ('VNRevivalLicenses/'+$license.Name))) -ne $license.Value){throw 'Installed font license differs'}}
$original=[IO.File]::ReadAllText((Join-Path $Destination 'original-game.txt'))
if((Hash (Join-Path $original 'Police.exe')) -ne $manifest.sourceAppIdentity.executableSha256 -or (Hash (Join-Path $original 'Police_Data\globalgamemanagers')) -ne $manifest.sourceAppIdentity.globalGameManagersSha256){throw 'Original executable identity changed'}
$games=@(Get-Process Police -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq (Join-Path $Destination 'Police.exe')} | Select-Object Id,Path,StartTime,CPU)
$status=$null;$installer=$null;$workers=@()
if($InstallerReceipt){
 $receipt=Get-Content -LiteralPath $InstallerReceipt -Raw -Encoding UTF8 | ConvertFrom-Json
 $candidate=Get-Process -Id $receipt.pid -ErrorAction SilentlyContinue
 if($candidate -and $candidate.Path -eq $receipt.path -and $candidate.StartTime.ToUniversalTime().ToString('o') -eq $receipt.startedUtc){$installer=@{pid=$candidate.Id;path=$candidate.Path;startedUtc=$receipt.startedUtc}}
 $temp=Split-Path (Split-Path (Split-Path $receipt.path));$statusFile=Join-Path $temp ('VNRevival-Police-Installer-'+$receipt.pid+'.txt')
 if(Test-Path -LiteralPath $statusFile){$status=[IO.File]::ReadAllText($statusFile)}
 $workers=@(Get-CimInstance Win32_Process | Where-Object {$_.ParentProcessId -eq $receipt.pid -and $_.Name -eq 'powershell.exe'} | Select-Object ProcessId,ParentProcessId,CreationDate)
}
$log=Join-Path (Split-Path $Destination) 'game.log'
$report=@{capturedUtc=[DateTime]::UtcNow.ToString('o');locale=$locale;runtimeLocale=$owned.runtimeLocale;catalogSha256=$catalogHash;languages=@($catalog.languages).Count;installedLanguageCount=1;licenseFilesExact=$true;unselectedLibraryAbsent=$true;installedOutputs=$checks;ownershipFiles=@($owned.files.PSObject.Properties).Count;originalExecutableIdentityExact=$true;games=$games;installer=$installer;installerStatus=$status;workers=$workers;redirectedLogExists=(Test-Path -LiteralPath $log);defaultUnityLogExists=(Test-Path -LiteralPath (Join-Path $Destination 'Police_Data\output_log.txt'))}
[IO.File]::WriteAllText($Output,($report|ConvertTo-Json -Depth 10),[Text.UTF8Encoding]::new($false))
