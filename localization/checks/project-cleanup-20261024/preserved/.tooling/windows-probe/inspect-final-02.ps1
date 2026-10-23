$repo='\\Mac\Home\Desktop\This is police'
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$repo\scripts\inspect-windows-installation.ps1" -Package "$repo\dist\1.0.0\windows\This Is the Police Languages" -Destination 'C:\Users\antonkrutov\AppData\Local\VNRevival\ThisIsThePolice\Game' -InstallerReceipt "$repo\.tooling\windows-probe\final-installer-process.json" -Output "$repo\.tooling\windows-probe\final-install-inspection-02.json"
exit $LASTEXITCODE
