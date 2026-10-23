$ErrorActionPreference='Stop'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$r=Get-Content "$out\windowed-game-process-07.json" -Raw|ConvertFrom-Json
$games=@(Get-Process Police -ErrorAction SilentlyContinue|ForEach-Object{@{pid=$_.Id;path=$_.Path;startedUtc=$_.StartTime.ToUniversalTime().ToString('o')}})
if($games.Count -ne 1 -or $games[0].pid -ne $r.pid -or $games[0].path -ne $r.path -or $games[0].startedUtc -ne $r.startedUtc){throw 'Expected one exact task-owned game instance'}
$dest=Split-Path $r.path
$owned=Get-Content (Join-Path $dest '.vnr-ownership.json') -Raw|ConvertFrom-Json
$actual=@(Get-ChildItem $dest -Recurse -File -Force|Where-Object Name -ne '.vnr-ownership.json'|ForEach-Object {$_.FullName.Substring($dest.Length+1).Replace('\','/')})
if($actual.Count -ne @($owned.fileNames).Count -or @($actual|Where-Object {$_ -notin $owned.fileNames}).Count){throw 'Runtime changed the protected filename set'}
foreach($f in $owned.files.PSObject.Properties){if((Get-FileHash -LiteralPath (Join-Path $dest $f.Name) -Algorithm SHA256).Hash.ToLowerInvariant() -ne $f.Value){throw 'Runtime changed an owned file'}}
if($owned.siteLocale -ne 'he' -or (Test-Path (Join-Path $dest 'VNRevivalLanguages'))){throw 'Single-language state differs'}
$stream=[IO.FileStream]::new($r.log,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
$memory=[IO.MemoryStream]::new()
try{$stream.CopyTo($memory);$snapshot=$memory.ToArray()}finally{$stream.Dispose();$memory.Dispose()}
$log=[Text.Encoding]::UTF8.GetString($snapshot)
if(!$log.Contains('VNR_FONT locale=1023 active=True') -or !$log.Contains('Loaded Settings from file. Language: HebrewVNRevival')){throw 'Native Hebrew startup/persistence marker missing'}
[IO.File]::WriteAllBytes("$out\windows-windowed-08.log",$snapshot)
@{status='passed';utc=[DateTime]::UtcNow.ToString('o');games=$games;locale=$owned.siteLocale;runtimeLocale=$owned.runtimeLocale;ownedFilesExact=@($owned.files.PSObject.Properties).Count;allFileNamesExact=$actual.Count;singleLanguage=$true;redirectedLog=$r.log;defaultLogAbsent=!(Test-Path (Join-Path $dest 'Police_Data\output_log.txt'));nativeSettingsRestoredHebrew=$true;nativeFontRuntimeActive=$true}|ConvertTo-Json -Depth 6|Set-Content "$out\final-runtime-08.json"
