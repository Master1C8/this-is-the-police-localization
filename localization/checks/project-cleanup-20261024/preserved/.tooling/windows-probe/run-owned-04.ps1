$repo='\\Mac\Home\Desktop\This is police'
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$repo\scripts\test-windows-owned-inventory.ps1" -Repository $repo -Output 'C:\Windows\Temp\vnr-police-owned-tests-04'
$code=$LASTEXITCODE
if(Test-Path 'C:\Windows\Temp\vnr-police-owned-tests-04\result.json'){Copy-Item 'C:\Windows\Temp\vnr-police-owned-tests-04\result.json' "$repo\.tooling\windows-probe\owned-tests-04.json"}
exit $code
