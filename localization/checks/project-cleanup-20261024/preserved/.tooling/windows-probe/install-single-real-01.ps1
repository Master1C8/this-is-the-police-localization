$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$repo='\\Mac\Home\Desktop\This is police';$out="$repo\.tooling\windows-probe"
$extract=Get-Content "$out\single-extracted-01.json" -Raw|ConvertFrom-Json
$package=Split-Path $extract.path;$dest=Join-Path $env:LOCALAPPDATA 'VNRevival\ThisIsThePolice\Game'
if(Get-Process Police -ErrorAction SilentlyContinue){throw 'Game running; preserve owner session'}
$backend=Join-Path $package 'Resources\install.ps1'
if((Get-FileHash $backend -Algorithm SHA256).Hash.ToLowerInvariant() -ne '8c6bbe38550c028b8b62959bb0c952099bc19239c210bb358f353237791c6586'){throw 'Packaged backend differs'}
$saveRoots=@((Join-Path $env:USERPROFILE 'AppData\LocalLow\Weappy'),(Join-Path $env:USERPROFILE 'AppData\LocalLow\Weappy Studio'))
function Saves(){ $x=@{};foreach($root in $saveRoots){if(Test-Path $root){Get-ChildItem $root -Recurse -File -Force|ForEach-Object{$x[$_.FullName]=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}}};return $x }
$before=Saves;$old=Get-Content (Join-Path $dest '.vnr-ownership.json') -Raw|ConvertFrom-Json
$unchangedId=(& fsutil.exe file queryfileid (Join-Path $dest 'Police.exe')|Out-String)
if($LASTEXITCODE -ne 0){throw 'Cannot capture file identity'}
$watch=[Diagnostics.Stopwatch]::StartNew();$start=[DateTime]::UtcNow.ToString('o')
& powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $backend -BaseDirectory $package -StatusFile "$out\single-real-01.status" -GamePathFile "$out\single-real-01.game" -Locale he
$code=$LASTEXITCODE;$watch.Stop();$after=Saves
$same=$before.Count -eq $after.Count;foreach($k in $before.Keys){if($before[$k] -ne $after[$k]){$same=$false}}
$idSame=((& fsutil.exe file queryfileid (Join-Path $dest 'Police.exe')|Out-String) -eq $unchangedId)
@{exit=$code;elapsedSeconds=$watch.Elapsed.TotalSeconds;startedUtc=$start;finishedUtc=[DateTime]::UtcNow.ToString('o');priorLocale=$old.siteLocale;locale='he';savesUnchanged=$same;unchangedExecutableFileIdentity=$idSame;unselectedLibraryAbsent=!(Test-Path (Join-Path $dest 'VNRevivalLanguages'));status=[IO.File]::ReadAllText("$out\single-real-01.status");package=$package;backendSha256=(Get-FileHash $backend -Algorithm SHA256).Hash.ToLowerInvariant()}|ConvertTo-Json|Set-Content "$out\single-real-01.json"
if($code -ne 0 -or !$same -or !$idSame){throw 'Real installation verification failed'}
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$repo\scripts\inspect-windows-installation.ps1" -Package $package -Destination $dest -InstallerReceipt "$out\single-installer-process-01.json" -Output "$out\single-inspection-01.json"
exit $LASTEXITCODE
