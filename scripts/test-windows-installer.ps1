param([Parameter(Mandatory=$true)][string]$Repository,[Parameter(Mandatory=$true)][string]$Output,[switch]$ResumeFresh)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$fixture=Join-Path $Output 'fixture';$src=Join-Path $Output 'source';$dest=Join-Path $Output 'owned-game';$resources=Join-Path $fixture 'Resources';$payload=Join-Path $resources 'ModPayload'
function Hash([string]$p){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
function Json([string]$p,$x){[IO.File]::WriteAllText($p,($x | ConvertTo-Json -Depth 20),[Text.UTF8Encoding]::new($false))}
if(!$ResumeFresh){
 if(Test-Path -LiteralPath $Output){throw 'Preserve earlier test output'}
 New-Item $Output -ItemType Directory|Out-Null
New-Item (Join-Path $payload 'blobs') -ItemType Directory -Force | Out-Null
New-Item (Join-Path $payload 'manifests') -ItemType Directory | Out-Null
New-Item (Join-Path $src 'Police_Data') -ItemType Directory -Force | Out-Null
Copy-Item (Join-Path $Repository 'installer\Windows\install.ps1'),(Join-Path $Repository 'installer\Windows\Patch.cs') $resources
[IO.File]::WriteAllText((Join-Path $src 'Police.exe'),'fixture executable')
[IO.File]::WriteAllText((Join-Path $src 'Police_Data\globalgamemanagers'),'fixture identity')
[IO.File]::WriteAllText((Join-Path $src 'Police_Data\resources.assets'),'original:abcdefghij')
[IO.File]::WriteAllText((Join-Path $src 'owner-save.sav'),'keep owner save')
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
function Make-Patch([string]$path,[string]$value){
 $zip=[IO.Compression.ZipFile]::Open($path,[IO.Compression.ZipArchiveMode]::Create)
 $c=[IO.BinaryWriter]::new($zip.CreateEntry('control').Open());$c.Write([byte]0);$c.Write([long]0);$c.Write([long]9);$c.Write([byte]1);$c.Write([long]0);$c.Write([long]9);$c.Dispose()
 $e=$zip.CreateEntry('literal').Open();$text=[Text.Encoding]::UTF8.GetBytes($value);$e.Write($text,0,$text.Length);$e.Dispose();$zip.Dispose()
}
$targetBytes=[Text.Encoding]::UTF8.GetBytes('original:localized')
Make-Patch (Join-Path $payload 'blobs/patch.zip') 'localized'
Make-Patch (Join-Path $payload 'blobs/it.zip') 'different'
[IO.File]::WriteAllText((Join-Path $Output 'it.assets'),'original:different')
[IO.File]::WriteAllBytes((Join-Path $Output 'expected.assets'),$targetBytes)
[IO.File]::WriteAllText((Join-Path $payload 'blobs\helper.dll'),'fixture helper')
$helperZip=[IO.Compression.ZipFile]::Open((Join-Path $payload 'blobs/helper.zip'),[IO.Compression.ZipArchiveMode]::Create)
$helperStream=$helperZip.CreateEntry('file').Open();$helperBytes=[IO.File]::ReadAllBytes((Join-Path $payload 'blobs/helper.dll'));$helperStream.Write($helperBytes,0,$helperBytes.Length);$helperStream.Dispose();$helperZip.Dispose()
$entries=@(@{path='Police_Data/resources.assets';operation='patch';payload='blobs/patch.zip';sourceSha256=(Hash (Join-Path $src 'Police_Data/resources.assets'));patchSha256=(Hash (Join-Path $payload 'blobs/patch.zip'));outputSha256=(Hash (Join-Path $Output 'expected.assets'))},@{path='Police_Data/helper.dll';operation='new-file';payload='blobs/helper.zip';compressed=$true;outputSha256=(Hash (Join-Path $payload 'blobs/helper.dll'))})
New-Item (Join-Path $payload 'LICENSES') -ItemType Directory|Out-Null
[IO.File]::WriteAllText((Join-Path $payload 'LICENSES/OFL.txt'),'fixture font license')
$manifest=@{licenseFiles=@{'OFL.txt'=(Hash (Join-Path $payload 'LICENSES/OFL.txt'))};schemaVersion=2;siteLocale='ru';runtimeLocale='RussianVNRevival';sourceAppIdentity=@{executableSha256=(Hash (Join-Path $src 'Police.exe'));globalGameManagersSha256=(Hash (Join-Path $src 'Police_Data/globalgamemanagers'))};entries=$entries}
$languages=@(0..23 | ForEach-Object { @{siteLocale= @('ru','it')[$_%2]+$(if($_ -gt 1){$_}else{''});manifest='manifests/ru.json'} })
foreach($l in $languages){
 $local=$manifest|ConvertTo-Json -Depth 20|ConvertFrom-Json
 $local.siteLocale=$l.siteLocale
 if($l.siteLocale -eq 'it'){$local.entries[0].payload='blobs/it.zip';$local.entries[0].patchSha256=Hash (Join-Path $payload 'blobs/it.zip');$local.entries[0].outputSha256=Hash (Join-Path $Output 'it.assets')}
 $l.manifest='manifests/'+$l.siteLocale+'.json';Json (Join-Path $payload $l.manifest) $local
}
$files=@{};Get-ChildItem $payload -Recurse -File | ForEach-Object {$files[$_.FullName.Substring($payload.Length+1).Replace('\','/')]=Hash $_.FullName}
Json (Join-Path $payload 'catalog.json') @{schemaVersion=1;languages=$languages;files=$files}
}
$dest=$src;$results=[Collections.Generic.List[object]]::new()
if($ResumeFresh){
 $prior=Get-Content (Join-Path $Output 'progress.json') -Raw|ConvertFrom-Json
 if(@($prior).Count -ne 2 -or $prior[0].name -ne 'fresh-rollback' -or $prior[1].name -ne 'fresh'){throw 'Resume requires the exact verified fresh checkpoint'}
 if((Hash (Join-Path $resources 'install.ps1')) -ne (Hash (Join-Path $Repository 'installer/Windows/install.ps1'))){throw 'Backend changed since checkpoint'}
 if(Test-Path (Join-Path $src '.vnrevival-police/transaction')){throw 'Checkpoint has pending transaction'}
 foreach($r in $prior){$results.Add($r)}
}
function Snapshot([string]$path){
 $h=@{};foreach($f in Get-ChildItem -LiteralPath $path -Recurse -File -Force){$h[$f.FullName.Substring($path.Length+1)]=Hash $f.FullName};return ($h|ConvertTo-Json -Compress -Depth 10)
}
function Run([string]$name,[int]$expected,[string]$reason='',[string]$fault='',[string]$locale='ru'){
 $status=Join-Path $Output ($name+'.status');$game=Join-Path $Output ($name+'.game')
 $arguments=@('-NoLogo','-NoProfile','-NonInteractive','-ExecutionPolicy','Bypass','-File',(Join-Path $resources 'install.ps1'),'-BaseDirectory',$fixture,'-StatusFile',$status,'-GamePathFile',$game,'-GamePath',$src,'-Locale',$locale)
 if($fault){$arguments+=@('-Fault',$fault)}
 & powershell.exe @arguments
 $actual=$LASTEXITCODE;$message=if(Test-Path $status){[IO.File]::ReadAllText($status)}else{''}
 if($actual -ne $expected -or ($reason -and !$message.Contains($reason))){throw "$name failed: exit $actual, $message"}
 if($actual -eq 0 -and [IO.File]::ReadAllText($game) -ne $src){throw 'Launch target is not the installed game'}
 $results.Add(@{name=$name;exit=$actual;message=$message})
 Json (Join-Path $Output 'progress.json') $results.ToArray()
}
if($ResumeFresh){$originalAsset=Hash (Join-Path $src '.vnrevival-police/originals/Police_Data/resources.assets')}else{
 $originalAsset=Hash (Join-Path $src 'Police_Data/resources.assets')
 Run 'fresh-rollback' 1 'Injected after-file-2 failure' 'after-file-2'
 if((Hash (Join-Path $src 'Police_Data/resources.assets')) -ne $originalAsset -or (Test-Path (Join-Path $src 'Police_Data/helper.dll'))){throw 'First-install rollback did not restore vanilla game'}
 Run 'fresh' 0
}
if([IO.File]::ReadAllText((Join-Path $src 'Police_Data/resources.assets')) -ne 'original:localized'){throw 'Incorrect real patch output'}
if([IO.File]::ReadAllText((Join-Path $src 'Police_Data/helper.dll')) -ne 'fixture helper'){throw 'Compressed helper differs'}
$meta=Join-Path $src '.vnrevival-police';$state=Join-Path $meta 'state.json'
if((Hash (Join-Path $meta 'originals/Police_Data/resources.assets')) -ne $originalAsset){throw 'Original backup differs'}
if(@(Get-ChildItem (Join-Path $meta 'originals') -Recurse -File).Count -ne 1){throw 'Backup includes files that were not overwritten'}
if(Test-Path (Join-Path $Output 'owned-game')){throw 'Separate game created'}
if([IO.File]::ReadAllText((Join-Path $meta 'licenses/OFL.txt')) -ne 'fixture font license'){throw 'License missing'}
# Match read-only files copied from the actual frozen SMB payload.
$readOnlyLicense=Join-Path $meta 'licenses/OFL.txt'
[IO.File]::SetAttributes($readOnlyLicense,([IO.File]::GetAttributes($readOnlyLicense) -bor [IO.FileAttributes]::ReadOnly))
$first=Snapshot $src;$backups=Snapshot (Join-Path $meta 'originals')
Run 'repeat' 0
if((Snapshot $src) -ne $first){throw 'Repeat changed verified first installation'}
[IO.File]::WriteAllText((Join-Path $src 'other-mod.txt'),'owner mod')
[IO.File]::WriteAllText((Join-Path $src 'owner-save.sav'),'owner changed save')
$unchangedId=(& fsutil.exe file queryfileid (Join-Path $src 'owner-save.sav')|Out-String)
if($LASTEXITCODE -ne 0){throw 'Cannot verify unchanged file identity'}
$prior=Snapshot $src
foreach($fault in @('after-stage-0','before-publish','after-file-0','after-file-2','after-publish')){
 Run ('rollback-'+$fault) 1 ('Injected '+$fault+' failure') $fault 'it'
 if((Snapshot $src) -ne $prior){throw ('Rollback changed prior selected files: '+$fault)}
}
foreach($fault in @('crash-after-file-0','crash-after-file-2','crash-readonly-before-replace')){
 Run $fault 73 '' $fault 'it'
 if(!(Test-Path (Join-Path $meta 'transaction/journal.json'))){throw 'Crash did not retain journal'}
 Run ('recover-'+$fault) 1 'Injected after-stage-0 failure' 'after-stage-0' 'it'
 if((Snapshot $src) -ne $prior){throw 'Prior state was not recovered before retry preparation'}
 if(([IO.File]::GetAttributes($readOnlyLicense) -band [IO.FileAttributes]::ReadOnly) -eq 0){throw 'Readonly flag not recovered after process interruption'}
}
Run 'switch' 0 '' '' 'it'
if([IO.File]::ReadAllText((Join-Path $src 'Police_Data/resources.assets')) -ne 'original:different'){throw 'Switch did not apply distinct language bytes'}
if((Get-Content $state -Raw|ConvertFrom-Json).siteLocale -ne 'it'){throw 'Selection not persisted'}
if((Snapshot (Join-Path $meta 'originals')) -ne $backups){throw 'Language switch replaced original backup'}
if(([IO.File]::GetAttributes($readOnlyLicense) -band [IO.FileAttributes]::ReadOnly) -eq 0){throw 'Read-only destination attribute lost during switch'}
if([IO.File]::ReadAllText((Join-Path $src 'other-mod.txt')) -ne 'owner mod' -or [IO.File]::ReadAllText((Join-Path $src 'owner-save.sav')) -ne 'owner changed save'){throw 'Unrelated mod/save changed'}
if((& fsutil.exe file queryfileid (Join-Path $src 'owner-save.sav')|Out-String) -ne $unchangedId){throw 'Untouched file was recopied'}
$switched=Snapshot $src
Run 'switch-repeat' 0 '' '' 'it'
if((Snapshot $src) -ne $switched){throw 'Repeat switch changed files'}
Run 'return-ru' 0
Run 'committed-crash' 73 '' 'crash-after-commit' 'it'
Run 'committed-recovery' 1 'Injected after-stage-0 failure' 'after-stage-0' 'ru'
if((Snapshot $src) -ne $switched){throw 'Committed recovery lost new language'}
[IO.File]::WriteAllText((Join-Path $src 'Police_Data/resources.assets'),'owner changed translation')
Run 'changed-translation' 1 'installed translation or backup has changed' '' 'ru'
if([IO.File]::ReadAllText((Join-Path $src 'Police_Data/resources.assets')) -ne 'owner changed translation'){throw 'Owner translation overwritten'}
[IO.File]::WriteAllText((Join-Path $src 'Police_Data/resources.assets'),'original:different')
Run 'restored-translation-control' 0 '' '' 'it'
$backup=Join-Path $meta 'originals/Police_Data/resources.assets';$bytes=[IO.File]::ReadAllBytes($backup)
[IO.File]::WriteAllText($backup,'bad backup')
Run 'damaged-backup' 1 'Original backup verification failed' '' 'ru'
[IO.File]::WriteAllBytes($backup,$bytes)
# Reject missing protected-file hashes with otherwise valid package and identity.
$stateBytes=[IO.File]::ReadAllBytes($state);$stateValue=Get-Content $state -Raw|ConvertFrom-Json;$stateValue.files.PSObject.Properties.Remove('Police_Data/resources.assets');Json $state $stateValue
Run 'incomplete-state' 1 'inventory is incomplete' '' 'ru'
[IO.File]::WriteAllBytes($state,$stateBytes)
Run 'restored-backup-state-control' 0 '' '' 'it'
Run 'unknown-locale' 1 'Unknown localization language' '' 'missing'
$exe=Join-Path $src 'Police.exe';$exeBytes=[IO.File]::ReadAllBytes($exe)
Copy-Item 'C:\Windows\System32\PING.EXE' $exe -Force
$p=Start-Process -FilePath $exe -ArgumentList @('-t','127.0.0.1') -PassThru -WindowStyle Hidden
try{Run 'native-running-game' 1 'Close This Is the Police'}finally{Stop-Process -Id $p.Id -ErrorAction SilentlyContinue;$p.WaitForExit();[IO.File]::WriteAllBytes($exe,$exeBytes)}
Run 'native-running-positive-control' 0 '' '' 'it'
[IO.File]::AppendAllText((Join-Path $payload 'blobs/helper.zip'),'tamper')
Run 'damaged-payload' 1 'translation package is damaged'
Json (Join-Path $Output 'result.json') @{status='passed';tests=$results.ToArray();boundary='Native Windows PowerShell 5.1 and .NET patch code; real in-place file replacement, immutable backups, process exits and journal recovery on small synthetic resources. Save/mod identity preserved. Real GOG files and GUI checked separately.'}
