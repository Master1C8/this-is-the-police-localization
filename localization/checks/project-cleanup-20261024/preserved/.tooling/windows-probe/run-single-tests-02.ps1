$repo='\\Mac\Home\Desktop\This is police'
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$repo\.tooling\single-language-windows-tests-02\scripts\test-windows-installer.ps1" -Repository "$repo\.tooling\single-language-windows-tests-02" -Output 'C:\Windows\Temp\vnr-police-single-tests-02'
$code=$LASTEXITCODE
Copy-Item 'C:\Windows\Temp\vnr-police-single-tests-02\*.json' "$repo\.tooling\single-language-windows-tests-02" -Force
exit $code
