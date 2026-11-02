param([Parameter(Mandatory=$true)][string]$Repository,[Parameter(Mandatory=$true)][string]$Package,[Parameter(Mandatory=$true)][string]$Output,[string]$Locales='all',[string]$NativeHost='')
$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
if(Test-Path $Output){throw 'Preserve earlier runtime checks'}
New-Item $Output -ItemType Directory | Out-Null
$managed='C:\Program Files\GOG Galaxy\Games\This Is the Police\Police_Data\Managed'
$payload=Join-Path $Package 'Resources\ModPayload'
function Hash([string]$p){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
$catalog=Get-Content (Join-Path $payload 'catalog.json') -Raw -Encoding UTF8 | ConvertFrom-Json
foreach($f in $catalog.files.PSObject.Properties){if((Hash (Join-Path $payload $f.Name)) -ne $f.Value){throw 'Package file differs'}}
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -Path (Join-Path $Package 'Resources\Patch.cs') -ReferencedAssemblies System.IO.Compression,System.IO.Compression.FileSystem
$probe=Join-Path $Output 'LaunchLanguageProbe.exe';$hostExe=Join-Path $Output 'WindowsMonoHost.exe'
if(!$NativeHost){$NativeHost="$Repository\.tooling\windows-probe\WindowsMonoHost-v2.exe"}
Copy-Item -LiteralPath $NativeHost -Destination $hostExe
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /noconfig /nostdlib ('/out:'+$probe) ('/reference:'+$managed+'\mscorlib.dll') ('/reference:'+$managed+'\System.dll') ('/reference:'+$managed+'\System.Xml.dll') "$Repository\installer\Tests\LaunchLanguageProbe.cs"
if($LASTEXITCODE){throw 'Probe compilation failed'}
$config=(Get-Content "$Repository\localization\runtime-locales.json" -Raw -Encoding UTF8 | ConvertFrom-Json).locales
$records=[Collections.Generic.List[object]]::new()
$selected=@($catalog.languages | Where-Object {$Locales -eq 'all' -or $_.siteLocale -in $Locales.Split(',')})
if(!$selected.Count -or ($Locales -ne 'all' -and $selected.Count -ne $Locales.Split(',').Count)){throw 'Unknown or repeated test locale'}
foreach($language in $selected){
 $loc=$language.siteLocale;$lane=Join-Path $Output $loc;New-Item $lane -ItemType Directory | Out-Null
 $manifest=Get-Content (Join-Path $payload $language.manifest) -Raw -Encoding UTF8 | ConvertFrom-Json
 foreach($name in @('Assembly-CSharp.dll','UnityEngine.dll','VnrFontRuntime.dll')){
  $entry=@($manifest.entries | Where-Object {$_.path.EndsWith('/Managed/'+$name)})[0];$target=Join-Path $lane $name;$blob=Join-Path $payload $entry.payload
  if($entry.operation -eq 'new-file'){[VnrPatch]::Extract($blob,$target)}else{$original=Join-Path $managed $name;if((Hash $original) -ne $entry.sourceSha256){$original=Join-Path 'C:\Program Files\GOG Galaxy\Games\This Is the Police\.vnrevival-police\originals\Police_Data\Managed' $name};if((Hash $original) -ne $entry.sourceSha256){throw 'Native input changed'};[VnrPatch]::Apply($original,$blob,$target)}
  if((Hash $target) -ne $entry.outputSha256){throw 'Native output differs'}
 }
 $targets=Join-Path $Output ($loc+'.targets.b64')
 $candidate=Join-Path $Repository $config.$loc.candidatePath
 if((Hash $candidate) -ne $manifest.candidateSha256){throw 'Final translation differs from package'}
 $rows=@(Get-Content -LiteralPath $candidate -Encoding UTF8 | ForEach-Object {$_ | ConvertFrom-Json})
 if($rows.Count -ne 10297){throw 'Unexpected shaping workload'}
 [IO.File]::WriteAllLines($targets,[string[]]@($rows | ForEach-Object {[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($_.target))}))
 $info=[Diagnostics.ProcessStartInfo]::new($hostExe);$value=$config.$loc.runtimeValue
 $info.Arguments='"'+$managed+'" "'+$probe+'" "'+$lane+'" '+$value+' "'+$targets+'"'
 $info.UseShellExecute=$false;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
 $process=[Diagnostics.Process]::Start($info);$stdout=$process.StandardOutput.ReadToEnd();$stderr=$process.StandardError.ReadToEnd();$process.WaitForExit()
 [IO.File]::WriteAllText((Join-Path $Output ($loc+'.log')),$stdout+$stderr)
 if($process.ExitCode -ne 0 -or !$stdout.Contains("PASS|$value|$($language.runtimeLocale)|")){throw "Native runtime probe failed: $loc : $stdout $stderr"}
 if($loc -in @('ar','fa','he','hi','th') -and !$stdout.Contains('|shaped=10297')){throw "Full complex-script workload did not run: $loc"}
 $records.Add(@{locale=$loc;runtimeValue=$value;runtimeLocale=$language.runtimeLocale;stdout=$stdout;assemblySha256=(Hash (Join-Path $lane 'Assembly-CSharp.dll'));logSha256=(Hash (Join-Path $Output ($loc+'.log')))})
 [IO.File]::WriteAllText((Join-Path $Output 'progress.json'),(@{completed=$records.Count;total=$selected.Count;results=$records.ToArray()}|ConvertTo-Json -Depth 8))
}
[IO.File]::WriteAllText((Join-Path $Output 'result.json'),(@{status='passed';catalogSha256=(Hash (Join-Path $payload 'catalog.json'));results=$records.ToArray();boundary='Final package assembly patches and compressed helpers restored by Windows patch code; actual Windows game Mono runs native settings publication and enum persistence. Uninitialized settings replace Unity constructors; scenes and player profiles are not loaded.'}|ConvertTo-Json -Depth 10))
