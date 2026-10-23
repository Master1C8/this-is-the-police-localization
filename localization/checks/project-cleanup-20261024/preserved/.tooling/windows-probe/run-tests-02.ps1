$repo='\\Mac\Home\Desktop\This is police'
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$repo\scripts\test-windows-installer.ps1" -Repository $repo -Output 'C:\Windows\Temp\vnr-police-tests-02'
Copy-Item 'C:\Windows\Temp\vnr-police-tests-02\*.json' "$repo\.tooling\windows-probe" -Force
exit $LASTEXITCODE
