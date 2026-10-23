$ErrorActionPreference='Stop'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$package='C:\Users\ANTONK~1\AppData\Local\Temp\VnrPoliceFast-04\This Is the Police Languages'
$status=Join-Path $env:TEMP 'vnr-police-profile-05.status';$game=Join-Path $env:TEMP 'vnr-police-profile-05.game'
$w=[Diagnostics.Stopwatch]::StartNew()
& powershell.exe -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$out\profile-backend-05.ps1" -BaseDirectory $package -StatusFile $status -GamePathFile $game -Locale he
$code=$LASTEXITCODE;$elapsed=$w.Elapsed.TotalSeconds
$message=if(Test-Path $status){[IO.File]::ReadAllText($status)}else{'No status file'}
@{exit=$code;seconds=$elapsed;message=$message;boundary='Actual final package and original game inputs; running-game guard intentionally stops before updating. Only prefix phase timing is meaningful.'}|ConvertTo-Json|Set-Content "$out\worker-profile-05.json"
Copy-Item (Join-Path $env:TEMP 'vnr-police-profile-05.log') "$out\backend-profile-05.log"
if($code -ne 1 -or !$message.Contains('Close the localized game')){throw 'Profile did not reach intended running-game guard'}
