param([Parameter(Mandatory=$true)][string]$Repository,[Parameter(Mandatory=$true)][string]$Output)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
if(Test-Path -LiteralPath $Output){throw 'Preserve earlier test output'}
New-Item $Output -ItemType Directory | Out-Null
$fixture=Join-Path $Output 'fixture';$src=Join-Path $Output 'source';$dest=Join-Path $Output 'owned-game';$resources=Join-Path $fixture 'Resources';$payload=Join-Path $resources 'ModPayload'
New-Item (Join-Path $payload 'blobs') -ItemType Directory -Force | Out-Null
New-Item (Join-Path $payload 'manifests') -ItemType Directory | Out-Null
New-Item (Join-Path $src 'Police_Data') -ItemType Directory -Force | Out-Null
Copy-Item (Join-Path $Repository 'installer\Windows\install.ps1'),(Join-Path $Repository 'installer\Windows\Patch.cs') $resources
function Hash([string]$p){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
function Json([string]$p,$x){[IO.File]::WriteAllText($p,($x | ConvertTo-Json -Depth 20),[Text.UTF8Encoding]::new($false))}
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
$results=[Collections.Generic.List[object]]::new()
function Run([string]$name,[int]$expected,[string]$reason='',[string]$fault='',[string]$locale='ru',[string]$destination=$dest){
 $status=Join-Path $Output ($name+'.status');$game=Join-Path $Output ($name+'.game')
 $arguments=@('-NoLogo','-NoProfile','-NonInteractive','-ExecutionPolicy','Bypass','-File',(Join-Path $resources 'install.ps1'),'-BaseDirectory',$fixture,'-StatusFile',$status,'-GamePathFile',$game,'-GamePath',$src,'-Destination',$destination,'-Locale',$locale)
 if($fault){$arguments+=@('-Fault',$fault)}
 & powershell.exe @arguments
 $actual=$LASTEXITCODE;$message=[IO.File]::ReadAllText($status)
 if($actual -ne $expected -or ($reason -and !$message.Contains($reason))){throw "$name failed: exit $actual, $message"}
 $results.Add(@{name=$name;exit=$actual;message=$message})
 Json (Join-Path $Output 'progress.json') $results.ToArray()
}
Run 'fresh' 0
if([IO.File]::ReadAllText((Join-Path $dest 'Police_Data/resources.assets')) -ne 'original:localized'){throw 'Incorrect patch output'}
if([IO.File]::ReadAllText((Join-Path $dest 'selected-locale.txt')) -ne 'ru'){throw 'Locale not persisted'}
if([IO.File]::ReadAllText((Join-Path $dest 'Police_Data/helper.dll')) -ne 'fixture helper'){throw 'Compressed helper output differs'}
if(Test-Path (Join-Path $dest 'VNRevivalLanguages')){throw 'Unselected language library was installed'}
if([IO.File]::ReadAllText((Join-Path $dest 'VNRevivalLicenses/OFL.txt')) -ne 'fixture font license'){throw 'Selected font license missing'}
$unchangedId=(& fsutil.exe file queryfileid (Join-Path $dest 'owner-save.sav') | Out-String)
if($LASTEXITCODE -ne 0){throw 'Cannot verify unchanged file identity'}
$firstOwnership=Hash (Join-Path $dest '.vnr-ownership.json')
Run 'repeat' 0
if((Hash (Join-Path $dest '.vnr-ownership.json')) -ne $firstOwnership){throw 'Repeat ownership differs'}
[IO.File]::WriteAllText((Join-Path $dest 'owner-save.sav'),'preserve changed unowned content')
foreach($fault in @('before-publish','between-renames','after-publish')){
 Run ('rollback-'+$fault) 1 ('Injected '+$fault+' failure') $fault 'it'
 if((Hash (Join-Path $dest '.vnr-ownership.json')) -ne $firstOwnership -or [IO.File]::ReadAllText((Join-Path $dest 'selected-locale.txt')) -ne 'ru'){throw 'Rollback changed prior selection or inventory'}
 if([IO.File]::ReadAllText((Join-Path $dest 'Police_Data/resources.assets')) -ne 'original:localized'){throw 'Rollback changed shared file bytes'}
 if([IO.File]::ReadAllText((Join-Path $dest 'owner-save.sav')) -ne 'preserve changed unowned content'){throw 'Rollback changed an unowned asset'}
}
Run 'switch' 0 '' '' 'it'
if([IO.File]::ReadAllText((Join-Path $dest 'selected-locale.txt')) -ne 'it'){throw 'Selection did not persist'}
if([IO.File]::ReadAllText((Join-Path $dest 'Police_Data/resources.assets')) -ne 'original:different'){throw 'Switched output differs'}
if((& fsutil.exe file queryfileid (Join-Path $dest 'owner-save.sav') | Out-String) -ne $unchangedId){throw 'Language switch recopied unchanged game files'}
if(Test-Path (Join-Path $dest 'VNRevivalLanguages')){throw 'Switch installed unselected language library'}
if([IO.File]::ReadAllText((Join-Path $dest 'owner-save.sav')) -ne 'preserve changed unowned content'){throw 'Switch changed an unowned asset'}
[IO.File]::WriteAllText((Join-Path $dest 'Police_Data/resources.assets'),'owner changed translation')
Run 'changed-translation' 1 'existing localized copy has changed' '' 'it'
if([IO.File]::ReadAllText((Join-Path $dest 'Police_Data/resources.assets')) -ne 'owner changed translation'){throw 'Modified translation overwritten'}
[IO.File]::WriteAllText((Join-Path $dest 'Police_Data/resources.assets'),'original:different')
Run 'restored-translation-positive-control' 0 '' '' 'it'
[IO.File]::WriteAllText((Join-Path $dest 'other-mod.txt'),'owner mod')
Run 'changed-copy' 1 'existing localized copy has changed'
if([IO.File]::ReadAllText((Join-Path $dest 'other-mod.txt')) -ne 'owner mod'){throw 'Other mod changed'}
$foreign=Join-Path $Output 'foreign';New-Item $foreign -ItemType Directory | Out-Null
[IO.File]::WriteAllText((Join-Path $foreign 'owner.txt'),'owner data')
Run 'foreign-destination' 1 'destination belongs to another application' '' 'ru' $foreign
Run 'unknown-locale' 1 'Unknown localization language' '' 'missing'
[IO.File]::AppendAllText((Join-Path $payload 'blobs/helper.zip'),'tamper')
Run 'damaged-payload' 1 'translation package is damaged'
if([IO.File]::ReadAllText((Join-Path $src 'Police_Data/resources.assets')) -ne 'original:abcdefghij' -or [IO.File]::ReadAllText((Join-Path $src 'owner-save.sav')) -ne 'keep owner save'){throw 'Original or save changed'}
Json (Join-Path $Output 'result.json') @{status='passed';tests=$results.ToArray();boundary='Real packaged Windows backend and patch code on synthetic tiny game assets; Unchanged assets retain their file identity and modified contents; SHA-256 guards every installer-owned translation, license, metadata and launch file. Real-game UI and runtime are separate.'}
