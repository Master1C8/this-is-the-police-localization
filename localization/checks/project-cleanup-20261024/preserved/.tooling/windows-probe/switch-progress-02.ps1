$parent='C:\Users\antonkrutov\AppData\Local\VNRevival\ThisIsThePolice'
$r=@{utc=[DateTime]::UtcNow.ToString('o');dirs=@(Get-ChildItem -LiteralPath $parent -Directory|ForEach-Object{@{name=$_.Name;files=@(Get-ChildItem -LiteralPath $_.FullName -Recurse -File).Count}});workers=@(Get-CimInstance Win32_Process -Filter "ProcessId=8656" | Select-Object ProcessId,ReadTransferCount,WriteTransferCount,KernelModeTime,UserModeTime)}
[IO.File]::WriteAllText('\\Mac\Home\Desktop\This is police\.tooling\windows-probe\switch-progress-02.json',($r|ConvertTo-Json -Depth 6))
