param([Parameter(Mandatory=$true)][string]$Repository,[Parameter(Mandatory=$true)][string]$Output,[string]$Previous='C:\Windows\Temp\vnr-police-in-place-tests-02')
# Focused current-contract regression; the complete test suite includes this pair.
$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
if(Test-Path -LiteralPath $Output){throw 'Preserve earlier results'}
New-Item $Output -ItemType Directory|Out-Null
$src=Join-Path $Output 'source';$fixture=Join-Path $Output 'fixture'
Copy-Item (Join-Path $Previous 'source') $src -Recurse
Copy-Item (Join-Path $Previous 'fixture') $fixture -Recurse
$meta=Join-Path $src '.vnrevival-police';$owner=Join-Path $meta 'owner.json'
$o=Get-Content $owner -Raw|ConvertFrom-Json;$o.gamePath=$src
$o|ConvertTo-Json -Depth 10|Set-Content $owner -Encoding UTF8
# The full suite deliberately damages this blob in its final negative case.
$zip=Join-Path $fixture 'Resources/ModPayload/blobs/helper.zip';$catalog=Get-Content (Join-Path $fixture 'Resources/ModPayload/catalog.json') -Raw|ConvertFrom-Json
if((Get-FileHash $zip).Hash.ToLowerInvariant() -ne $catalog.files.'blobs/helper.zip'){
 $b=[IO.File]::ReadAllBytes($zip)
 if([Text.Encoding]::UTF8.GetString($b[($b.Length-6)..($b.Length-1)]) -ne 'tamper'){throw 'Unknown prior blob damage'}
 [IO.File]::WriteAllBytes($zip,$b[0..($b.Length-7)])
}
Copy-Item (Join-Path $Repository 'installer/Windows/install.ps1') (Join-Path $fixture 'Resources/install.ps1') -Force
$state=Join-Path $meta 'state.json';$saved=[IO.File]::ReadAllBytes($state)
$record=[Text.Encoding]::UTF8.GetString($saved)|ConvertFrom-Json;$locale=$record.siteLocale
$record.files.PSObject.Properties.Remove('Police_Data/resources.assets')
$record|ConvertTo-Json -Depth 30|Set-Content $state -Encoding UTF8
$results=@()
foreach($kind in @('missing-hash','complete-state')){
 if($kind -eq 'complete-state'){[IO.File]::WriteAllBytes($state,$saved)}
 $status=Join-Path $Output ($kind+'.status');$target=Join-Path $Output ($kind+'.game')
 & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File (Join-Path $fixture 'Resources/install.ps1') -BaseDirectory $fixture -StatusFile $status -GamePathFile $target -GamePath $src -Locale $locale
 $code=$LASTEXITCODE;$message=[IO.File]::ReadAllText($status)
 if($kind -eq 'missing-hash'){if($code -ne 1 -or !$message.Contains('inventory is incomplete')){throw 'Missing hash was not rejected at the intended boundary'}}
 elseif($code -ne 0 -or [IO.File]::ReadAllText($target) -ne $src){throw 'Matching complete-state positive control failed'}
 $results+=@{name=$kind;exit=$code;message=$message}
}
@{status='passed';tests=$results;boundary='In-place current inventory missing protected hash with valid package, backups and game identity; complete-state positive control.'}|ConvertTo-Json -Depth 10|Set-Content (Join-Path $Output 'result.json') -Encoding UTF8
