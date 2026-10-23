$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$repo='\\Mac\Home\Desktop\This is police';$package="$repo\dist\1.0.0\This Is the Police Languages Windows 1.0.0"
$out="$repo\.tooling\windows-probe"
if(Get-Process Police -ErrorAction SilentlyContinue){throw 'Game already running; preserve owner session'}
$saveRoots=@((Join-Path $env:USERPROFILE 'AppData\LocalLow\Weappy'),(Join-Path $env:USERPROFILE 'AppData\LocalLow\Weappy Studio'))
function Saves(){
 $files=@{};foreach($root in $saveRoots){if(Test-Path $root){Get-ChildItem $root -Recurse -File -Force | ForEach-Object {$files[$_.FullName]=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}}};return $files
}
$before=Saves
[IO.File]::WriteAllText("$out\saves-before-install-v2.json",($before | ConvertTo-Json))
[IO.File]::WriteAllText("$out\real-install-v2-identity.json",(@{user=[Security.Principal.WindowsIdentity]::GetCurrent().Name;destination=(Join-Path $env:LOCALAPPDATA 'VNRevival\ThisIsThePolice\Game');startedUtc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json))
& powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$package\Resources\install.ps1" -BaseDirectory $package -StatusFile "$out\real-install-v2-status.txt" -GamePathFile "$out\real-install-v2-game.txt" -Locale ru
$code=$LASTEXITCODE;$after=Saves
$unchanged=$before.Count -eq $after.Count
foreach($key in $before.Keys){if($before[$key] -ne $after[$key]){$unchanged=$false}}
[IO.File]::WriteAllText("$out\real-install-v2-result.json",(@{exit=$code;saveFiles=$before.Count;savesUnchanged=$unchanged;status=[IO.File]::ReadAllText("$out\real-install-v2-status.txt");finishedUtc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json))
if(!$unchanged){throw 'Save inventory changed'}
exit $code
