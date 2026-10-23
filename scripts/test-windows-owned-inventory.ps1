param([Parameter(Mandatory=$true)][string]$Repository,[Parameter(Mandatory=$true)][string]$Output,[string]$Previous='C:\Windows\Temp\vnr-police-single-tests-03')
$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
if(Test-Path $Output){throw 'Preserve prior results'}
New-Item $Output -ItemType Directory|Out-Null
$fixture=Join-Path $Output 'fixture';$dest=Join-Path $Output 'owned-game';$src=Join-Path $Previous 'source'
Copy-Item (Join-Path $Previous 'fixture') $fixture -Recurse
Copy-Item (Join-Path $Previous 'owned-game') $dest -Recurse
$extra=Join-Path $dest 'other-mod.txt'
if([IO.File]::ReadAllText($extra) -ne 'owner mod'){throw 'Unexpected fixture extra'}
Remove-Item -LiteralPath $extra
$payload=Join-Path $fixture 'Resources\ModPayload';$zip=Join-Path $payload 'blobs\helper.zip'
$bytes=[IO.File]::ReadAllBytes($zip)
if([Text.Encoding]::UTF8.GetString($bytes[($bytes.Length-6)..($bytes.Length-1)]) -ne 'tamper'){throw 'Unexpected prior damage fixture'}
[IO.File]::WriteAllBytes($zip,$bytes[0..($bytes.Length-7)])
$catalog=Get-Content (Join-Path $payload 'catalog.json') -Raw|ConvertFrom-Json
if((Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant() -ne $catalog.files.'blobs/helper.zip'){throw 'Fixture package restoration differs'}
$backend=Join-Path $fixture 'Resources\install.ps1'
$baseline=Join-Path $Output 'baseline.ps1';Copy-Item $backend $baseline
Copy-Item (Join-Path $Repository 'installer\Windows\install.ps1') $backend -Force
$receipt=Join-Path $dest '.vnr-ownership.json';$saved=[IO.File]::ReadAllText($receipt)
$owned=$saved|ConvertFrom-Json;$owned.files.PSObject.Properties.Remove('Police_Data/resources.assets')
[IO.File]::WriteAllText($receipt,($owned|ConvertTo-Json -Depth 30))
$damaged=[IO.File]::ReadAllText($receipt)
$results=@()
function Run([string]$name,[string]$script,[int]$expected,[string]$reason=''){
 $status=Join-Path $Output ($name+'.status');$game=Join-Path $Output ($name+'.game')
 & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $script -BaseDirectory $fixture -StatusFile $status -GamePathFile $game -GamePath $src -Destination $dest -Locale it
 $code=$LASTEXITCODE;$message=[IO.File]::ReadAllText($status)
 if($code -ne $expected -or ($reason -and !$message.Contains($reason))){throw "$name failed: $code $message"}
 return @{name=$name;exit=$code;message=$message}
}
$results+=Run 'baseline-missing-owned-hash' $baseline 0
$results+=Run 'reject-missing-owned-hash' $backend 1 'existing localized copy has changed'
if([IO.File]::ReadAllText($receipt) -ne $damaged){throw 'Rejected receipt changed'}
[IO.File]::WriteAllText($receipt,$saved)
$results+=Run 'complete-inventory-positive-control' $backend 0
if([IO.File]::ReadAllText($receipt) -ne $saved){throw 'Positive control rewrote receipt'}
@{status='passed';tests=$results;backendSha256=(Get-FileHash $backend -Algorithm SHA256).Hash.ToLowerInvariant();baselineSha256=(Get-FileHash $baseline -Algorithm SHA256).Hash.ToLowerInvariant();boundary='Missing protected-file SHA rejected with matching filename inventory, valid package, source and selected locale. Prior baseline accepted the same damaged receipt; restored positive control passes.'}|ConvertTo-Json -Depth 8|Set-Content (Join-Path $Output 'result.json')
