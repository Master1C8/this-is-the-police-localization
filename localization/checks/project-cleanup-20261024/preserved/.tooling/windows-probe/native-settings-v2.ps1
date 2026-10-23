$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$repo='\\Mac\Home\Desktop\This is police'
$managed='C:\Program Files\GOG Galaxy\Games\This Is the Police\Police_Data\Managed'
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /noconfig /nostdlib /out:C:\Windows\Temp\PoliceLaunchLanguageProbe-v2.exe ('/reference:'+$managed+'\mscorlib.dll') ('/reference:'+$managed+'\System.dll') ('/reference:'+$managed+'\System.Xml.dll') "$repo\installer\Tests\LaunchLanguageProbe.cs"
if($LASTEXITCODE){throw 'Native probe compile failed'}
Copy-Item "$repo\.tooling\windows-probe\WindowsMonoHost-v2.exe" 'C:\Windows\Temp\WindowsMonoHost-v2.exe' -Force
$info=[Diagnostics.ProcessStartInfo]::new('C:\Windows\Temp\WindowsMonoHost-v2.exe')
$info.Arguments='"C:\Program Files\GOG Galaxy\Games\This Is the Police\Police_Data\Managed" "C:\Windows\Temp\PoliceLaunchLanguageProbe-v2.exe" "'+$repo+'\localization\candidates\windows-installer-20261023-01\build\ru" 1000'
$info.UseShellExecute=$false;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$p=[Diagnostics.Process]::Start($info);$out=$p.StandardOutput.ReadToEnd();$err=$p.StandardError.ReadToEnd();$p.WaitForExit()
[IO.File]::WriteAllText("$repo\.tooling\windows-probe\native-settings-ru-v2.json",(@{exit=$p.ExitCode;stdout=$out;stderr=$err}|ConvertTo-Json))
exit $p.ExitCode
