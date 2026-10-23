$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$repo='\\Mac\Home\Desktop\This is police'
$csc='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /out:C:\Windows\Temp\PoliceLaunchLanguageProbe.exe "$repo\installer\Tests\LaunchLanguageProbe.cs"
if($LASTEXITCODE){throw 'Probe compilation failed'}
$config='<?xml version="1.0"?><configuration><startup useLegacyV2RuntimeActivationPolicy="true"><supportedRuntime version="v4.0"/></startup><runtime><loadFromRemoteSources enabled="true"/></runtime></configuration>'
[IO.File]::WriteAllText('C:\Windows\Temp\PoliceLaunchLanguageProbe.exe.config',$config)
& 'C:\Windows\Temp\PoliceLaunchLanguageProbe.exe' "$repo\localization\candidates\windows-installer-20261023-01\build\ru" 1000 > "$repo\.tooling\windows-probe\settings-ru.txt" 2>&1
exit $LASTEXITCODE
