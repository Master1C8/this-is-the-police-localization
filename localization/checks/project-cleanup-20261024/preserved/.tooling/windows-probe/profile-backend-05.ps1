param(
 [Parameter(Mandatory=$true)][string]$BaseDirectory,
 [Parameter(Mandatory=$true)][string]$StatusFile,
 [Parameter(Mandatory=$true)][string]$GamePathFile,
 [string]$GamePath='', [string]$Locale='ru', [string]$Destination='',
 [string]$Fault=''
)
$profileWatch=[Diagnostics.Stopwatch]::StartNew()
function Mark([string]$name){[IO.File]::AppendAllText((Join-Path $env:TEMP 'vnr-police-profile-05.log'),([DateTime]::UtcNow.ToString('o')+' '+$profileWatch.Elapsed.TotalSeconds+' '+$name+"`r`n"))}
Mark 'entry'
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
function Hash([string]$p){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
function Write-Json([string]$p,$value){[IO.File]::WriteAllText($p,($value | ConvertTo-Json -Depth 30),[Text.UTF8Encoding]::new($false))}
function Safe([string]$root,[string]$relative){
 if([IO.Path]::IsPathRooted($relative) -or $relative -match '(^|[\\/])\.\.?([\\/]|$)' -or $relative.Contains(':')){throw 'Unsafe package path'}
 $p=[IO.Path]::GetFullPath((Join-Path $root $relative));$r=[IO.Path]::GetFullPath($root).TrimEnd('\')+'\'
 if(!$p.StartsWith($r,[StringComparison]::OrdinalIgnoreCase)){throw 'Unsafe package path'}
 $cursor=$p
 while($cursor){if([IO.File]::Exists($cursor) -or [IO.Directory]::Exists($cursor)){if(([IO.File]::GetAttributes($cursor) -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'Unsafe link preserved'}};$cursor=[IO.Path]::GetDirectoryName($cursor)}
 return $p
}
function Paths([string]$root){
 $result=[Collections.Generic.List[string]]::new();$queue=[Collections.Generic.Queue[string]]::new();$queue.Enqueue($root)
 while($queue.Count){$dir=$queue.Dequeue();foreach($f in Get-ChildItem -LiteralPath $dir -Force){
  if(($f.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'Unsafe link preserved'}
  if($f.PSIsContainer){$queue.Enqueue($f.FullName)}else{$rel=$f.FullName.Substring($root.Length+1).Replace('\','/');if($rel -ne '.vnr-ownership.json'){$result.Add($rel)}}
 }}
 return $result.ToArray()
}
function Owned-Path([string]$relative){
 return $relative -in @('Police.exe','Police_Data/globalgamemanagers','selected-locale.txt','original-game.txt') -or $relative -in @($manifest.entries.path) -or $relative.StartsWith('VNRevivalLicenses/') -or $relative.StartsWith('VNRevivalLanguages/')
}
function Owned-Names($owned){
 if($owned.PSObject.Properties['fileNames']){return @($owned.fileNames)}
 return @($owned.files.PSObject.Properties.Name)
}
function Inventory([string]$root){
 $result=@{}
 foreach($relative in (Paths $root)){if(Owned-Path $relative){$result[$relative]=Hash (Safe $root $relative)}}
 return $result
}
function Test-Inventory([string]$root,$owned){
 $actual=@(Paths $root);$expected=@(Owned-Names $owned)
 if($actual.Count -ne $expected.Count -or @($actual | Where-Object {$_ -notin $expected}).Count){throw 'The existing localized copy has changed and will be preserved.'}
 foreach($relative in $actual){
  if((Owned-Path $relative) -and !$owned.files.PSObject.Properties[$relative]){throw 'The existing localized copy has changed and will be preserved.'}
 }
 foreach($file in $owned.files.PSObject.Properties){
  if((Owned-Path $file.Name) -and (Hash (Safe $root $file.Name)) -ne $file.Value){throw 'The existing localized copy has changed and will be preserved.'}
 }
}
function Assert-NotRunning([string]$root){
 foreach($p in Get-Process Police -ErrorAction SilentlyContinue){if(!$p.Path -or $p.Path.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Close the localized game before updating it.'}}
}
$lock=$null;$stage=$null;$backup=$null;$journal=$null;$published=$false;$hadDestination=$false;$reuseOwned=$false
try {
 Mark 'catalog-start'
 $payload=Join-Path $BaseDirectory 'Resources\ModPayload'
 $catalog=Get-Content -LiteralPath (Join-Path $payload 'catalog.json') -Raw -Encoding UTF8 | ConvertFrom-Json
 if($catalog.schemaVersion -ne 1 -or @($catalog.languages).Count -ne 24){throw 'The translation package is damaged.'}
 $language=@($catalog.languages | Where-Object siteLocale -eq $Locale)
 if($language.Count -ne 1){throw 'Unknown localization language.'}
 foreach($file in $catalog.files.PSObject.Properties){if((Hash (Safe $payload $file.Name)) -ne $file.Value){throw 'The translation package is damaged.'}}
 Mark 'catalog-verified'
 $manifest=Get-Content -LiteralPath (Safe $payload $language[0].manifest) -Raw -Encoding UTF8 | ConvertFrom-Json
 if($manifest.siteLocale -ne $Locale -or $manifest.schemaVersion -ne 2 -or @($manifest.entries).Count -lt 1){throw 'The translation package is damaged.'}
 if(!$GamePath){
  $remembered=Join-Path $env:LOCALAPPDATA 'VNRevival\ThisIsThePolice\Game\original-game.txt'
  if(Test-Path -LiteralPath $remembered){$GamePath=[IO.File]::ReadAllText($remembered)}
 }
 if(!$GamePath){
  foreach($r in @('HKLM:\SOFTWARE\WOW6432Node\GOG.com\Games','HKLM:\SOFTWARE\GOG.com\Games')){
   foreach($key in Get-ChildItem $r -ErrorAction SilentlyContinue){$v=Get-ItemProperty $key.PSPath;if($v.PSObject.Properties['gameName'] -and $v.gameName -eq 'This Is the Police'){$GamePath=$v.path;break}}
  }
  if(!$GamePath){$GamePath='C:\Program Files\GOG Galaxy\Games\This Is the Police'}
 }
 $GamePath=[IO.Path]::GetFullPath($GamePath).TrimEnd('\')
 if(!$Destination){$Destination=Join-Path $env:LOCALAPPDATA 'VNRevival\ThisIsThePolice\Game'}
 $Destination=[IO.Path]::GetFullPath($Destination).TrimEnd('\')
 if($Destination -eq $GamePath -or $Destination.StartsWith($GamePath+'\',[StringComparison]::OrdinalIgnoreCase) -or $GamePath.StartsWith($Destination+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Original and localized game folders must be separate.'}
 if((Hash (Safe $GamePath 'Police.exe')) -ne $manifest.sourceAppIdentity.executableSha256 -or (Hash (Safe $GamePath 'Police_Data/globalgamemanagers')) -ne $manifest.sourceAppIdentity.globalGameManagersSha256){throw 'Choose the supported original GOG Windows version of This Is the Police.'}
 foreach($license in $manifest.licenseFiles.PSObject.Properties){if((Hash (Safe $payload ('LICENSES/'+$license.Name))) -ne $license.Value){throw 'The translation package is damaged.'}}
 foreach($entry in $manifest.entries){$src=Safe $GamePath $entry.path;if($entry.operation -eq 'new-file'){if(Test-Path -LiteralPath $src){throw 'An unknown mod file will be preserved.'}}elseif((Hash $src) -ne $entry.sourceSha256){throw 'The original game version differs from this package.'}}
 $null=Safe (Split-Path $Destination) (Split-Path $Destination -Leaf)
 Mark 'source-verified'
 $parent=Split-Path $Destination;[IO.Directory]::CreateDirectory($parent) | Out-Null
 $lock=[IO.File]::Open($Destination+'.lock',[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
 $journal=$Destination+'.journal.json'
 if(Test-Path -LiteralPath $journal){
  $j=Get-Content -LiteralPath $journal -Raw | ConvertFrom-Json
  if($j.destination -ne $Destination -or !$j.stage.StartsWith($Destination+'.stage-') -or !$j.backup.StartsWith($Destination+'.backup-')){throw 'Unsafe recovery journal.'}
  if((Test-Path -LiteralPath $j.backup) -and !(Test-Path -LiteralPath $Destination)){Move-Item -LiteralPath $j.backup -Destination $Destination}
  if(Test-Path -LiteralPath $j.backup){throw 'A previous installation needs recovery; its backup was preserved.'}
  if(Test-Path -LiteralPath $j.stage){Remove-Item -LiteralPath $j.stage -Recurse -Force}
  Remove-Item -LiteralPath $journal
 }
 Assert-NotRunning $Destination
 if(Test-Path -LiteralPath $Destination){
  $own=Join-Path $Destination '.vnr-ownership.json'
  if(!(Test-Path -LiteralPath $own)){throw 'The destination belongs to another application and will be preserved.'}
  $owned=Get-Content -LiteralPath $own -Raw -Encoding UTF8 | ConvertFrom-Json
  if($owned.uniqueID -ne 'VNRevival.ThisIsThePolice.Windows'){throw 'The destination belongs to another application and will be preserved.'}
  Mark 'inventory-start'
  Test-Inventory $Destination $owned
  Mark 'inventory-end'
  $hadDestination=$true
  $reuseOwned=($owned.catalogSha256 -eq (Hash (Join-Path $payload 'catalog.json')) -and [IO.File]::ReadAllText((Join-Path $Destination 'original-game.txt')) -eq $GamePath)
  $licensesPresent=$true
  foreach($license in $manifest.licenseFiles.PSObject.Properties){$key='VNRevivalLicenses/'+$license.Name;if(!$owned.files.PSObject.Properties[$key] -or $owned.files.($key) -ne $license.Value){$licensesPresent=$false}}
  # Verify every installer-owned translation/launch file. Untouched assets are
  # preserved by file identity rather than repeatedly hashing gigabytes of movies.
  # Reopening must not copy the entire original game again.
  if($owned.PSObject.Properties['fileNames'] -and $licensesPresent -and $owned.catalogSha256 -eq (Hash (Join-Path $payload 'catalog.json')) -and $owned.siteLocale -eq $Locale -and !(Test-Path -LiteralPath (Join-Path $Destination 'VNRevivalLanguages')) -and [IO.File]::ReadAllText((Join-Path $Destination 'original-game.txt')) -eq $GamePath){
   Mark 'no-op-ready'
   [IO.File]::WriteAllText($GamePathFile,$Destination,[Text.UTF8Encoding]::new($false))
   [IO.File]::WriteAllText($StatusFile,'Selected language installed',[Text.UTF8Encoding]::new($false))
   exit 0
  }

 }
 $token=[Guid]::NewGuid().ToString('N');$stage=$Destination+'.stage-'+$token;$backup=$Destination+'.backup-'+$token
 Write-Json $journal @{destination=$Destination;stage=$stage;backup=$backup}
 [IO.Directory]::CreateDirectory($stage) | Out-Null
 foreach($reserved in @('VNRevivalLanguages','VNRevivalLicenses','.vnr-ownership.json','selected-locale.txt','original-game.txt')){if(Test-Path -LiteralPath (Join-Path $GamePath $reserved)){throw 'Unknown installer-owned path in source is preserved.'}}
 if($reuseOwned){
  # Stage only from the verified installer-owned copy, never hard-link the original.
  # All replacements below unlink their staged name before writing, so rollback
  # retains the prior bytes even when unchanged files share an NTFS file object.
  foreach($rel in (Owned-Names $owned)){
   if($rel.StartsWith('VNRevivalLanguages/')){continue}
   $target=Safe $stage $rel
   [IO.Directory]::CreateDirectory((Split-Path $target)) | Out-Null
   New-Item -ItemType HardLink -Path $target -Target (Safe $Destination $rel) -ErrorAction Stop | Out-Null
  }
 }else{
  $sourceBefore=@(Paths $GamePath)
  foreach($f in Get-ChildItem -LiteralPath $GamePath -Force){Copy-Item -LiteralPath $f.FullName -Destination $stage -Recurse -Force}
  $sourceAfter=@(Paths $GamePath)
  if($sourceBefore.Count -ne $sourceAfter.Count){throw 'Source changed during installation.'}
  if(@($sourceBefore|Where-Object {$_ -notin $sourceAfter}).Count){throw 'Source changed during installation.'}
  foreach($entry in $manifest.entries){if($entry.operation -ne 'new-file' -and (Hash (Safe $GamePath $entry.path)) -ne $entry.sourceSha256){throw 'Source changed during installation.'}}
 }
 Add-Type -AssemblyName System.IO.Compression.FileSystem
 Add-Type -Path (Join-Path $BaseDirectory 'Resources\Patch.cs') -ReferencedAssemblies System.IO.Compression,System.IO.Compression.FileSystem
 foreach($entry in $manifest.entries){
  if($reuseOwned -and $owned.files.PSObject.Properties[$entry.path] -and $owned.files.($entry.path) -eq $entry.outputSha256){continue}
  $target=Safe $stage $entry.path;$src=Safe $GamePath $entry.path;$blob=Safe $payload $entry.payload
  if(Test-Path -LiteralPath $target){Remove-Item -LiteralPath $target -Force}
  if($entry.operation -eq 'new-file'){if($entry.PSObject.Properties['compressed'] -and $entry.compressed){[VnrPatch]::Extract($blob,$target)}else{Copy-Item -LiteralPath $blob -Destination $target}}else{
   $patchsrc=$src;$base=$null
   if($entry.PSObject.Properties['base']){$base=$target+'.base';$b=$entry.base;if((Hash (Safe $payload $b.payload)) -ne $b.patchSha256){throw 'Damaged base patch'};[VnrPatch]::Apply($src,(Safe $payload $b.payload),$base);if((Hash $base) -ne $b.outputSha256){throw 'Base patch output differs'};$patchsrc=$base}
   [VnrPatch]::Apply($patchsrc,$blob,$target);if($base){Remove-Item -LiteralPath $base}
  }
  if((Hash $target) -ne $entry.outputSha256){throw 'Localized file verification failed.'}
 }
 foreach($license in $manifest.licenseFiles.PSObject.Properties){
  $relative='VNRevivalLicenses/'+$license.Name;$target=Safe $stage $relative
  if($reuseOwned -and $owned.files.PSObject.Properties[$relative] -and $owned.files.($relative) -eq $license.Value){continue}
  [IO.Directory]::CreateDirectory((Split-Path $target)) | Out-Null
  if(Test-Path -LiteralPath $target){Remove-Item -LiteralPath $target -Force}
  Copy-Item -LiteralPath (Safe $payload ('LICENSES/'+$license.Name)) -Destination $target
  if((Hash $target) -ne $license.Value){throw 'Localized license verification failed.'}
 }
 foreach($metadata in @('selected-locale.txt','original-game.txt')){
  $path=Join-Path $stage $metadata
  if(Test-Path -LiteralPath $path){Remove-Item -LiteralPath $path -Force}
 }
 [IO.File]::WriteAllText((Join-Path $stage 'selected-locale.txt'),$Locale,[Text.UTF8Encoding]::new($false))
 [IO.File]::WriteAllText((Join-Path $stage 'original-game.txt'),$GamePath,[Text.UTF8Encoding]::new($false))
 $stagedFiles=Inventory $stage
 if($reuseOwned){
  $replaced=@{};foreach($entry in $manifest.entries){$replaced[$entry.path]=$entry.outputSha256}
  foreach($license in $manifest.licenseFiles.PSObject.Properties){$replaced['VNRevivalLicenses/'+$license.Name]=$license.Value}
  foreach($file in $owned.files.PSObject.Properties){
   if(!(Owned-Path $file.Name) -or $file.Name -in @('selected-locale.txt','original-game.txt') -or $file.Name.StartsWith('VNRevivalLanguages/')){continue}
   $expected=if($replaced.ContainsKey($file.Name)){$replaced[$file.Name]}else{$file.Value}
   if($stagedFiles[$file.Name] -ne $expected){throw 'The localized copy changed during language selection; prior files were preserved.'}
  }
 }
 Write-Json (Join-Path $stage '.vnr-ownership.json') @{uniqueID='VNRevival.ThisIsThePolice.Windows';siteLocale=$Locale;runtimeLocale=$manifest.runtimeLocale;catalogSha256=(Hash (Join-Path $payload 'catalog.json'));files=$stagedFiles;fileNames=@(Paths $stage);inventoryScope='translation-and-launch-files-v2'}
 if($Fault -eq 'before-publish'){throw 'Injected before-publish failure'}
 Assert-NotRunning $Destination
 if(Test-Path -LiteralPath $Destination){Move-Item -LiteralPath $Destination -Destination $backup}
 if($Fault -eq 'between-renames'){throw 'Injected between-renames failure'}
 Move-Item -LiteralPath $stage -Destination $Destination;$stage=$null;$published=$true
 if($Fault -eq 'after-publish'){throw 'Injected after-publish failure'}
 [IO.File]::WriteAllText($GamePathFile,$Destination,[Text.UTF8Encoding]::new($false))
 [IO.File]::WriteAllText($StatusFile,'Selected language installed',[Text.UTF8Encoding]::new($false))
 if(Test-Path -LiteralPath $backup){Remove-Item -LiteralPath $backup -Recurse -Force};$backup=$null
 Remove-Item -LiteralPath $journal
 exit 0
} catch {
 $message=$_.Exception.Message
 try {
  if($backup -and (Test-Path -LiteralPath $backup)){
   if(Test-Path -LiteralPath $Destination){Remove-Item -LiteralPath $Destination -Recurse -Force}
   Move-Item -LiteralPath $backup -Destination $Destination;$backup=$null
  }
  if($published -and !$hadDestination -and (Test-Path -LiteralPath $Destination)){Remove-Item -LiteralPath $Destination -Recurse -Force}
  if($stage -and (Test-Path -LiteralPath $stage)){Remove-Item -LiteralPath $stage -Recurse -Force}
  if($journal -and (Test-Path -LiteralPath $journal) -and !$backup){Remove-Item -LiteralPath $journal}
 } catch {$message+=' Recovery remains pending; files were preserved.'}
 [IO.File]::WriteAllText($StatusFile,$message,[Text.UTF8Encoding]::new($false));exit 1
} finally {if($lock){$lock.Dispose()}}
