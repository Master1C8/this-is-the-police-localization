$ErrorActionPreference='Stop'
$p='C:\Program Files\GOG Galaxy\Games\This Is the Police\Police_Data\resources.assets'
$results=@()
foreach($mode in @('GetFileHash','SHA256Cng','GetFileHash','SHA256Cng')){
 $w=[Diagnostics.Stopwatch]::StartNew()
 if($mode -eq 'GetFileHash'){$hash=(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
 else{$h=[Security.Cryptography.SHA256Cng]::new();$f=[IO.File]::OpenRead($p);try{$hash=[BitConverter]::ToString($h.ComputeHash($f)).Replace('-','').ToLowerInvariant()}finally{$f.Dispose();$h.Dispose()}}
 $w.Stop();$results+=@{mode=$mode;sha256=$hash;seconds=$w.Elapsed.TotalSeconds;bytes=(Get-Item -LiteralPath $p).Length}
}
@{file=$p;results=$results;utc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json -Depth 6|Set-Content '\\Mac\Home\Desktop\This is police\.tooling\windows-probe\hash-speed-01.json'
