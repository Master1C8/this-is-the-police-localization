$ErrorActionPreference='Stop'
$base='\\Mac\Home\Desktop\This is police\installer\Windows'
$tokens=$null;$errors=$null
[System.Management.Automation.Language.Parser]::ParseFile((Join-Path $base 'install.ps1'),[ref]$tokens,[ref]$errors) | Out-Null
if($errors.Count){throw ($errors | Out-String)}
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -Path (Join-Path $base 'Patch.cs') -ReferencedAssemblies System.IO.Compression,System.IO.Compression.FileSystem
'Windows backend syntax and patch compilation passed'
