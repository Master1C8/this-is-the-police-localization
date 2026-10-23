param([Parameter(Mandatory=$true)][string]$Source,[Parameter(Mandatory=$true)][string]$Output)
# Read-only capture of pinned Windows build inputs. Never run on a modified source.
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$root=[IO.Path]::GetFullPath($Source).TrimEnd('\')
$out=[IO.Path]::GetFullPath($Output).TrimEnd('\')
if(Test-Path $out){throw 'Preserve existing snapshot'}
New-Item $out -ItemType Directory -Force | Out-Null
$names=@('Police.exe','goggame-1513553405.info','Police_Data\globalgamemanagers','Police_Data\resources.assets','Police_Data\level5','Police_Data\level12','Police_Data\level13','Police_Data\level18','Police_Data\level20','Police_Data\Managed\Assembly-CSharp.dll','Police_Data\Managed\UnityEngine.dll')
$records=@(foreach($name in $names){
$src=Join-Path $root $name
$before=(Get-FileHash $src -Algorithm SHA256).Hash.ToLower()
$dst=Join-Path $out $name
New-Item (Split-Path $dst) -ItemType Directory -Force | Out-Null
Copy-Item -LiteralPath $src -Destination $dst
$after=(Get-FileHash $src -Algorithm SHA256).Hash.ToLower()
$copied=(Get-FileHash $dst -Algorithm SHA256).Hash.ToLower()
if($before -ne $after -or $before -ne $copied){throw "Unstable source: $name"}
@{path=$name;sha256=$before;bytes=([IO.FileInfo]$src).Length}
})
@{root=$root;files=$records;capturedUtc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json -Depth 6 | Set-Content "$out\receipt.json" -Encoding UTF8
