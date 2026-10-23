$repo='\\Mac\Home\Desktop\This is police'
& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$repo\scripts\test-windows-language-runtime.ps1" -Repository $repo -Package "$repo\dist\1.0.0\This Is the Police Languages Windows" -Output 'C:\Windows\Temp\VnrPoliceRuntimeChecks-01'
$code=$LASTEXITCODE
$report="$repo\localization\checks\windows-installer-20261023\native-runtime"
New-Item $report -ItemType Directory -Force | Out-Null
Copy-Item 'C:\Windows\Temp\VnrPoliceRuntimeChecks-01\*.json','C:\Windows\Temp\VnrPoliceRuntimeChecks-01\*.log' $report -Force -ErrorAction SilentlyContinue
exit $code
