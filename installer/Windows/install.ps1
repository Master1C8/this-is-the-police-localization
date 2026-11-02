param(
 [Parameter(Mandatory=$true)][string]$BaseDirectory,
 [Parameter(Mandatory=$true)][string]$StatusFile,
 [Parameter(Mandatory=$true)][string]$GamePathFile,
 [string]$GamePath='', [string]$Locale='ru', [string]$Fault=''
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$identity='VNRevival.ThisIsThePolice.Windows.InPlace.v1';$meta='.vnrevival-police'
$lock=$null;$root=$null;$manifest=$null
function Hash([string]$p){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
function Safe([string]$base,[string]$relative){
 if(!$relative -or [IO.Path]::IsPathRooted($relative) -or $relative -match '(^|[\\/])\.\.?([\\/]|$)' -or $relative.Contains(':')){throw 'Unsafe package path'}
 $p=[IO.Path]::GetFullPath((Join-Path $base $relative));$r=[IO.Path]::GetFullPath($base).TrimEnd('\')+'\'
 if(!$p.StartsWith($r,[StringComparison]::OrdinalIgnoreCase)){throw 'Unsafe package path'}
 $cursor=$p
 while($cursor){if(Test-Path -LiteralPath $cursor){if(([IO.File]::GetAttributes($cursor) -band [IO.FileAttributes]::ReparsePoint) -ne 0){throw 'Unsafe link preserved'}};$cursor=[IO.Path]::GetDirectoryName($cursor)}
 return $p
}
function Replace-File([string]$src,[string]$dst){
 [IO.Directory]::CreateDirectory((Split-Path $dst)) | Out-Null
 # Frozen payloads may arrive over SMB as read-only. Only the prepared file
 # and exact installer-owned destination are adjusted; original backups remain immutable.
 $sourceAttributes=[IO.File]::GetAttributes($src)
 if(($sourceAttributes -band [IO.FileAttributes]::ReadOnly) -ne 0){[IO.File]::SetAttributes($src,($sourceAttributes -band (-bnot [IO.FileAttributes]::ReadOnly)))}
 $restoreReadOnly=$false
 if([IO.File]::Exists($dst)){$attributes=[IO.File]::GetAttributes($dst);$restoreReadOnly=(($attributes -band [IO.FileAttributes]::ReadOnly) -ne 0)}
 try{
  if($restoreReadOnly){[IO.File]::SetAttributes($dst,($attributes -band (-bnot [IO.FileAttributes]::ReadOnly)))}
  if($restoreReadOnly -and $Fault -eq 'crash-readonly-before-replace'){[Environment]::Exit(73)}
  # NullString is required: PowerShell 5.1 binds $null as an empty backup path.
  if([IO.File]::Exists($dst)){[IO.File]::Replace($src,$dst,[NullString]::Value)}else{[IO.File]::Move($src,$dst)}
 }catch{throw ('Could not replace '+$dst+': '+$_.Exception.Message)}
 finally{
  if($restoreReadOnly -and [IO.File]::Exists($dst)){[IO.File]::SetAttributes($dst,([IO.File]::GetAttributes($dst) -bor [IO.FileAttributes]::ReadOnly))}
 }
}
function Write-Json([string]$p,$value){
 $tmp=$p+'.tmp-'+[Guid]::NewGuid().ToString('N')
 $bytes=[Text.Encoding]::UTF8.GetBytes(($value | ConvertTo-Json -Depth 40))
 $f=[IO.File]::Open($tmp,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
 try{$f.Write($bytes,0,$bytes.Length);$f.Flush($true)}finally{$f.Dispose()}
 Replace-File $tmp $p
}
function Read-Json([string]$p){Get-Content -LiteralPath $p -Raw -Encoding UTF8 | ConvertFrom-Json}
function Map($value){$h=@{};foreach($p in $value.PSObject.Properties){$h[$p.Name]=[string]$p.Value};return $h}
function Assert-NotRunning{
 foreach($p in Get-Process Police -ErrorAction SilentlyContinue){if(!$p.Path -or $p.Path.Equals((Join-Path $GamePath 'Police.exe'),[StringComparison]::OrdinalIgnoreCase)){throw 'Close This Is the Police before installing or changing language.'}}
}
function Allowed([string]$name){return $name -in @($manifest.entries.path) -or $name -eq "$meta/state.json" -or $name.StartsWith("$meta/licenses/",[StringComparison]::Ordinal)}
function Matches($files){foreach($name in $files.Keys){if((Hash (Safe $GamePath $name)) -ne $files[$name]){throw 'An installed translation or backup has changed and will be preserved.'}}}
function Recover{
 $txn=Safe $root 'transaction'
 if(!(Test-Path -LiteralPath $txn)){return}
 $token=[IO.File]::ReadAllText((Safe $txn 'owner-token'));$parsed=[Guid]::Empty
 if(![Guid]::TryParse($token,[ref]$parsed)){throw 'Unsafe recovery journal.'}
 $journal=Safe $txn 'journal.json'
 # No journal means no game files have been published yet.
 if(!(Test-Path -LiteralPath $journal)){Remove-Item -LiteralPath $txn -Recurse -Force;return}
 $j=Read-Json $journal
 if($j.gamePath -ne $GamePath -or $j.token -ne $token){throw 'Unsafe recovery journal.'}
 $before=Map $j.before;$after=Map $j.after;$paths=@(@($before.Keys)+@($after.Keys)|Sort-Object -Unique)
 foreach($name in $paths){
  if(!(Allowed $name)){throw 'Unsafe recovery journal.'}
  $file=Safe $GamePath $name
  if(Test-Path -LiteralPath $file){
   $digest=Hash $file
   if($j.committed){if(!$after.ContainsKey($name) -or $digest -ne $after[$name]){throw 'An installed translation has changed; recovery preserved it.'}}
   elseif($digest -ne $before[$name] -and $digest -ne $after[$name]){throw 'An installed translation has changed; recovery preserved it.'}
  }elseif($j.committed -and $after.ContainsKey($name)){throw 'An installed translation is missing; recovery remains pending.'}
 }
 if(!$j.committed){
  foreach($name in $before.Keys){if((Hash (Safe $txn ('previous/'+$name))) -ne $before[$name]){throw 'Recovery backup verification failed.'}}
  $n=0
  foreach($name in $paths){
   $target=Safe $GamePath $name
   if($before.ContainsKey($name)){
    $snapshot=Safe $txn ('previous/'+$name)
    $originalReadOnly=(([IO.File]::GetAttributes($snapshot) -band [IO.FileAttributes]::ReadOnly) -ne 0)
    if(!(Test-Path -LiteralPath $target) -or (Hash $target) -ne $before[$name]){
     $temp=Safe $txn ('restore-'+$n);$n++
     Copy-Item -LiteralPath $snapshot -Destination $temp -Force
     Replace-File $temp $target
    }
    # A process may die after clearing ReadOnly but before replacing bytes.
    # Restore the prior flag even when the old bytes already match.
    $attributes=[IO.File]::GetAttributes($target)
    if($originalReadOnly){[IO.File]::SetAttributes($target,($attributes -bor [IO.FileAttributes]::ReadOnly))}
    else{[IO.File]::SetAttributes($target,($attributes -band (-bnot [IO.FileAttributes]::ReadOnly)))}
   }elseif(Test-Path -LiteralPath $target){Remove-Item -LiteralPath $target -Force}
  }
 }
 Remove-Item -LiteralPath $txn -Recurse -Force
}
try {
 $payload=Join-Path $BaseDirectory 'Resources\ModPayload'
 $catalog=Read-Json (Safe $payload 'catalog.json')
 if($catalog.schemaVersion -ne 1 -or @($catalog.languages).Count -ne 24){throw 'The translation package is damaged.'}
 $language=@($catalog.languages|Where-Object siteLocale -eq $Locale)
 if($language.Count -ne 1){throw 'Unknown localization language.'}
 foreach($file in $catalog.files.PSObject.Properties){if((Hash (Safe $payload $file.Name)) -ne $file.Value){throw 'The translation package is damaged.'}}
 $manifestPath=Safe $payload $language[0].manifest;$manifest=Read-Json $manifestPath
 if($manifest.siteLocale -ne $Locale -or $manifest.schemaVersion -ne 2 -or @($manifest.entries).Count -lt 1 -or @($manifest.entries.path|Sort-Object -Unique).Count -ne @($manifest.entries).Count){throw 'The translation package is damaged.'}
 if(!$GamePath){
  $remembered=Join-Path $env:LOCALAPPDATA 'VNRevival\ThisIsThePolice\installed-game.txt'
  $legacy=Join-Path $env:LOCALAPPDATA 'VNRevival\ThisIsThePolice\Game\original-game.txt'
  if(Test-Path -LiteralPath $remembered){$GamePath=[IO.File]::ReadAllText($remembered)}elseif(Test-Path -LiteralPath $legacy){$GamePath=[IO.File]::ReadAllText($legacy)}
 }
 if(!$GamePath){
  foreach($r in @('HKLM:\SOFTWARE\WOW6432Node\GOG.com\Games','HKLM:\SOFTWARE\GOG.com\Games')){
   foreach($key in Get-ChildItem $r -ErrorAction SilentlyContinue){$v=Get-ItemProperty $key.PSPath;if($v.PSObject.Properties['gameName'] -and $v.gameName -eq 'This Is the Police'){$GamePath=$v.path;break}}
  }
  if(!$GamePath){$GamePath='C:\Program Files\GOG Galaxy\Games\This Is the Police'}
 }
 $GamePath=[IO.Path]::GetFullPath($GamePath).TrimEnd('\')
 Assert-NotRunning
 if((Test-Path -LiteralPath (Join-Path $GamePath '.vnr-ownership.json')) -or (Hash (Safe $GamePath 'Police.exe')) -ne $manifest.sourceAppIdentity.executableSha256 -or (Hash (Safe $GamePath 'Police_Data/globalgamemanagers')) -ne $manifest.sourceAppIdentity.globalGameManagersSha256){throw 'Choose the supported installed GOG Windows version of This Is the Police.'}
 $originals=@{};$added=@()
 foreach($e in $manifest.entries){
  $null=Safe $GamePath $e.path
  if($e.operation -eq 'new-file'){$added+=,$e.path}else{$originals[$e.path]=$e.sourceSha256}
 }
 $root=Safe $GamePath $meta
 if(Test-Path -LiteralPath $root){
  $owner=Read-Json (Safe $root 'owner.json')
  if($owner.uniqueID -ne $identity -or $owner.gamePath -ne $GamePath){throw 'Unknown backup folder preserved.'}
 }else{
  foreach($e in $manifest.entries){$file=Safe $GamePath $e.path;if($e.operation -eq 'new-file'){if(Test-Path -LiteralPath $file){throw 'An unknown mod file will be preserved.'}}elseif((Hash $file) -ne $e.sourceSha256){throw 'The original game version differs from this package.'}}
  [IO.Directory]::CreateDirectory($root)|Out-Null
  Write-Json (Safe $root 'owner.json') @{uniqueID=$identity;gamePath=$GamePath}
 }
 $lock=[IO.File]::Open((Safe $root 'lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
 Recover
 $originalIndex=Safe $root 'originals.json'
 if(Test-Path -LiteralPath $originalIndex){
  $o=Read-Json $originalIndex;$saved=Map $o.files
  if($saved.Count -ne $originals.Count -or @($o.added).Count -ne $added.Count -or @($added|Where-Object {$_ -notin @($o.added)}).Count){throw 'Backup does not match this game version.'}
  foreach($name in $originals.Keys){if($saved[$name] -ne $originals[$name]){throw 'Backup does not match this game version.'}}
 }else{
  foreach($name in $originals.Keys){
   $src=Safe $GamePath $name;$dst=Safe $root ('originals/'+$name)
   if((Hash $src) -ne $originals[$name]){throw 'The original game version differs from this package.'}
   if(!(Test-Path -LiteralPath $dst)){[IO.Directory]::CreateDirectory((Split-Path $dst))|Out-Null;Copy-Item -LiteralPath $src -Destination $dst}
   if((Hash $dst) -ne $originals[$name]){throw 'Original backup verification failed.'}
  }
  foreach($name in $added){if(Test-Path -LiteralPath (Safe $GamePath $name)){throw 'An unknown mod file will be preserved.'}}
  Write-Json $originalIndex @{files=$originals;added=@($added)}
 }
 foreach($name in $originals.Keys){if((Hash (Safe $root ('originals/'+$name))) -ne $originals[$name]){throw 'Original backup verification failed.'}}
 $state=Safe $root 'state.json';$oldFiles=@{};$fingerprint=Hash $manifestPath;$unchanged=$false
 if(Test-Path -LiteralPath $state){
  $old=Read-Json $state;$oldFiles=Map $old.files
  if($old.uniqueID -ne $identity){throw 'Unknown translation state preserved.'}
  foreach($name in @($manifest.entries.path)){if(!$oldFiles.ContainsKey($name)){throw 'Installed translation inventory is incomplete.'}}
  foreach($name in $oldFiles.Keys){if(!(Allowed $name) -or $name -eq "$meta/state.json"){throw 'Unsafe translation inventory.'}}
  Matches $oldFiles
  $unchanged=($old.siteLocale -eq $Locale -and $old.packageSha256 -eq $fingerprint)
 }else{
  Matches $originals
  foreach($name in $added){if(Test-Path -LiteralPath (Safe $GamePath $name)){throw 'An unknown mod file will be preserved.'}}
 }
 if(!$unchanged){
  $txn=Safe $root 'transaction';[IO.Directory]::CreateDirectory($txn)|Out-Null
  $token=[Guid]::NewGuid().ToString();[IO.File]::WriteAllText((Safe $txn 'owner-token'),$token)
  $next=@{}
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  Add-Type -Path (Join-Path $BaseDirectory 'Resources\Patch.cs') -ReferencedAssemblies System.IO.Compression,System.IO.Compression.FileSystem
  $n=0
  foreach($e in $manifest.entries){
   $dst=Safe $txn ('staged/'+$e.path);[IO.Directory]::CreateDirectory((Split-Path $dst))|Out-Null
   $blob=Safe $payload $e.payload
   if($e.operation -eq 'new-file'){
    if($e.PSObject.Properties['compressed'] -and $e.compressed){[VnrPatch]::Extract($blob,$dst)}else{Copy-Item -LiteralPath $blob -Destination $dst}
   }else{
    $src=Safe $root ('originals/'+$e.path)
    if($e.PSObject.Properties['base']){
     $intermediate=Safe $txn ('base-'+$n);$b=$e.base
     if((Hash (Safe $payload $b.payload)) -ne $b.patchSha256){throw 'Damaged base patch'}
     [VnrPatch]::Apply($src,(Safe $payload $b.payload),$intermediate)
     if((Hash $intermediate) -ne $b.outputSha256){throw 'Base patch output differs'};$src=$intermediate
    }
    [VnrPatch]::Apply($src,$blob,$dst)
   }
   if((Hash $dst) -ne $e.outputSha256){throw 'Localized file verification failed.'}
   $next[$e.path]=$e.outputSha256
   if($Fault -eq ('after-stage-'+$n)){throw ('Injected '+$Fault+' failure')};$n++
  }
  foreach($license in $manifest.licenseFiles.PSObject.Properties){
   $name="$meta/licenses/"+$license.Name;$dst=Safe $txn ('staged/'+$name)
   [IO.Directory]::CreateDirectory((Split-Path $dst))|Out-Null
   Copy-Item -LiteralPath (Safe $payload ('LICENSES/'+$license.Name)) -Destination $dst
   if((Hash $dst) -ne $license.Value){throw 'License verification failed.'};$next[$name]=$license.Value
  }
  $stateName="$meta/state.json";$newState=Safe $txn ('staged/'+$stateName)
  [IO.Directory]::CreateDirectory((Split-Path $newState))|Out-Null
  Write-Json $newState @{uniqueID=$identity;siteLocale=$Locale;runtimeLocale=$manifest.runtimeLocale;packageSha256=$fingerprint;files=$next.Clone()}
  $next[$stateName]=Hash $newState
  $before=$oldFiles.Clone()
  if(Test-Path -LiteralPath $state){$before[$stateName]=Hash $state}
  if(!$oldFiles.Count){foreach($name in $originals.Keys){$before[$name]=$originals[$name]}}
  $paths=@(@($before.Keys)+@($next.Keys)|Sort-Object -Unique)
  foreach($name in $paths){
   $file=Safe $GamePath $name
   if($before.ContainsKey($name)){
    if((Hash $file) -ne $before[$name]){throw 'The installed game changed during preparation.'}
    $saved=Safe $txn ('previous/'+$name);[IO.Directory]::CreateDirectory((Split-Path $saved))|Out-Null
    Copy-Item -LiteralPath $file -Destination $saved
    if((Hash $saved) -ne $before[$name]){throw 'Rollback snapshot verification failed.'}
   }elseif(Test-Path -LiteralPath $file){throw 'An unknown mod file will be preserved.'}
  }
  $j=@{token=$token;gamePath=$GamePath;before=$before;after=$next;committed=$false};$journal=Safe $txn 'journal.json'
  Write-Json $journal $j
  Assert-NotRunning
  if($Fault -eq 'before-publish'){throw 'Injected before-publish failure'}
  $publication=@($paths|Where-Object {$_ -ne $stateName})+@($stateName);$n=0
  foreach($name in $publication){
   $target=Safe $GamePath $name
   if($before.ContainsKey($name)){if((Hash $target) -ne $before[$name]){throw 'The installed game changed during publication.'}}
   elseif(Test-Path -LiteralPath $target){throw 'An unknown mod file will be preserved.'}
   if($next.ContainsKey($name)){Replace-File (Safe $txn ('staged/'+$name)) $target}elseif(Test-Path -LiteralPath $target){Remove-Item -LiteralPath $target -Force}
   if($Fault -eq ('crash-after-file-'+$n)){[Environment]::Exit(73)}
   if($Fault -eq ('after-file-'+$n)){throw ('Injected '+$Fault+' failure')};$n++
  }
  if($Fault -eq 'after-publish'){throw 'Injected after-publish failure'}
  Matches $next
  $j.committed=$true;Write-Json $journal $j
  if($Fault -eq 'crash-after-commit'){[Environment]::Exit(73)}
  Recover
 }
 $remembered=Join-Path $env:LOCALAPPDATA 'VNRevival\ThisIsThePolice\installed-game.txt'
 [IO.Directory]::CreateDirectory((Split-Path $remembered))|Out-Null
 [IO.File]::WriteAllText($remembered,$GamePath,[Text.UTF8Encoding]::new($false))
 [IO.File]::WriteAllText($GamePathFile,$GamePath,[Text.UTF8Encoding]::new($false))
 [IO.File]::WriteAllText($StatusFile,'Selected language installed',[Text.UTF8Encoding]::new($false));exit 0
}catch{
 $message=$_.Exception.Message
 if($lock){try{Recover}catch{$message+=' Recovery remains pending; backups and changed files were preserved.'}}
 [IO.File]::WriteAllText($StatusFile,$message,[Text.UTF8Encoding]::new($false));exit 1
}finally{if($lock){$lock.Dispose()}}
