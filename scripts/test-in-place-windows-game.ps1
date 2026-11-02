param([Parameter(Mandatory=$true)][string]$Package,[Parameter(Mandatory=$true)][string]$GamePath,[Parameter(Mandatory=$true)][string]$Output,[switch]$ResumeVerification)
$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';Set-StrictMode -Version Latest
if(Test-Path -LiteralPath $Output){if(!$ResumeVerification){throw 'Preserve earlier verification'}}else{New-Item $Output -ItemType Directory -Force|Out-Null}
function Hash([string]$p){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
$payload=Join-Path $Package 'Resources/ModPayload';$catalog=Get-Content (Join-Path $payload 'catalog.json') -Raw|ConvertFrom-Json
$first=Get-Content (Join-Path $payload 'manifests/ru.json') -Raw|ConvertFrom-Json
if($ResumeVerification){
 if([IO.File]::ReadAllText((Join-Path $Output 'ru.status')) -ne 'Selected language installed' -or [IO.File]::ReadAllText((Join-Path $Output 'ru.game')) -ne $GamePath){throw 'Verified installed-game checkpoint required'}
 $state=Get-Content (Join-Path $GamePath '.vnrevival-police/state.json') -Raw|ConvertFrom-Json
 if($state.siteLocale -ne 'ru'){throw 'Checkpoint language changed'}
 foreach($e in $first.entries){if((Hash (Join-Path $GamePath $e.path)) -ne $e.outputSha256){throw 'Checkpoint output differs'}}
}
$changed=@($first.entries.path);$untouched=@{}
foreach($f in Get-ChildItem -LiteralPath $GamePath -Recurse -File -Force){
 $name=$f.FullName.Substring($GamePath.Length+1).Replace('\','/')
 if($name.StartsWith('.vnrevival-police/') -or $name -in $changed){continue}
 $untouched[$name]=@($f.Length,$f.LastWriteTimeUtc.Ticks)
}
$exeId=(& fsutil.exe file queryfileid (Join-Path $GamePath 'Police.exe')|Out-String)
if($LASTEXITCODE -ne 0){throw 'Cannot read original executable identity'}
$results=@()
foreach($locale in @('ru','he')){
 $status=Join-Path $Output ($locale+'.status');$launch=Join-Path $Output ($locale+'.game');$timer=[Diagnostics.Stopwatch]::StartNew()
 & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $Package 'Resources/install.ps1') -BaseDirectory $Package -StatusFile $status -GamePathFile $launch -GamePath $GamePath -Locale $locale
 if($LASTEXITCODE -ne 0){throw ([IO.File]::ReadAllText($status))}
 $timer.Stop()
 if([IO.File]::ReadAllText($launch) -ne $GamePath){throw 'Installer launched a separate game path'}
 $m=Get-Content (Join-Path $payload ('manifests/'+$locale+'.json')) -Raw|ConvertFrom-Json
 foreach($e in $m.entries){
  if((Hash (Join-Path $GamePath $e.path)) -ne $e.outputSha256){throw ('Installed bytes differ: '+$e.path)}
  if($e.PSObject.Properties['sourceSha256'] -and $e.sourceSha256 -and (Hash (Join-Path $GamePath ('.vnrevival-police/originals/'+$e.path))) -ne $e.sourceSha256){throw ('Original backup differs: '+$e.path)}
 }
 foreach($name in $untouched.Keys){$f=Get-Item -LiteralPath (Join-Path $GamePath $name) -Force;if($f.Length -ne $untouched[$name][0] -or $f.LastWriteTimeUtc.Ticks -ne $untouched[$name][1]){throw ('Unselected resource changed: '+$name)}}
 if((& fsutil.exe file queryfileid (Join-Path $GamePath 'Police.exe')|Out-String) -ne $exeId){throw 'Original executable was recopied'}
 $state=Get-Content (Join-Path $GamePath '.vnrevival-police/state.json') -Raw|ConvertFrom-Json
 if($state.siteLocale -ne $locale -or $state.runtimeLocale -ne $m.runtimeLocale){throw 'Installed selection differs'}
 $results+=@{locale=$locale;seconds=$timer.Elapsed.TotalSeconds;sameGamePath=$true;outputsExact=$true;originalBackupsExact=$true;untouchedExecutableFileId=$true;unselectedFiles=$untouched.Count}
 @{status='in-progress';results=$results}|ConvertTo-Json -Depth 8|Set-Content (Join-Path $Output 'progress.json') -Encoding UTF8
}
@{status='passed';results=$results;installedGame=$GamePath;resumedPostInstallVerification=[bool]$ResumeVerification;backendSha256=(Hash (Join-Path $Package 'Resources/install.ps1'));catalogSha256=(Hash (Join-Path $payload 'catalog.json'));boundary='Actual installed GOG Windows game; packaged native backend and patch code; original backups and outputs SHA-256 verified, unselected file sizes/timestamps preserved, original executable retains NTFS identity. Does not launch Unity or exercise Win32 UI.'}|ConvertTo-Json -Depth 8|Set-Content (Join-Path $Output 'result.json') -Encoding UTF8
