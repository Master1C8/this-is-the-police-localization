$ErrorActionPreference='Stop'
$out='\\Mac\Home\Desktop\This is police\.tooling\windows-probe'
$p='C:\Users\antonkrutov\AppData\Local\VNRevival\ThisIsThePolice\Game\Police_Data\output_log.txt'
$f=Get-Item -LiteralPath $p;$stream=[IO.File]::OpenRead($p);$b=New-Object byte[] 4096
$n=$stream.Read($b,0,$b.Length);$head=[Text.Encoding]::UTF8.GetString($b,0,$n)
$stream.Seek([Math]::Max(0,$stream.Length-4096),[IO.SeekOrigin]::Begin)|Out-Null
$n=$stream.Read($b,0,$b.Length);$tail=[Text.Encoding]::UTF8.GetString($b,0,$n);$stream.Dispose()
@{length=$f.Length;createdUtc=$f.CreationTimeUtc.ToString('o');writtenUtc=$f.LastWriteTimeUtc.ToString('o');head=$head;tail=$tail;games=@(Get-Process Police -ErrorAction SilentlyContinue|Select-Object Id,Path)}|ConvertTo-Json -Depth 5|Set-Content "$out\default-log-info-06.json"
