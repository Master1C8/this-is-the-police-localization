$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$repo='\\Mac\Home\Desktop\This is police'
Copy-Item "$repo\.tooling\windows-probe\WindowsMonoHost.exe" 'C:\Windows\Temp\WindowsMonoHost.exe' -Force
$info=[Diagnostics.ProcessStartInfo]::new('C:\Windows\Temp\WindowsMonoHost.exe')
$info.Arguments='"C:\Program Files\GOG Galaxy\Games\This Is the Police\Police_Data\Managed" "C:\Windows\Temp\PoliceLaunchLanguageProbe.exe" "'+$repo+'\localization\candidates\windows-installer-20261023-01\build\ru" 1000'
$info.UseShellExecute=$false;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$p=[Diagnostics.Process]::Start($info);$out=$p.StandardOutput.ReadToEnd();$err=$p.StandardError.ReadToEnd();$p.WaitForExit()
[IO.File]::WriteAllText("$repo\.tooling\windows-probe\native-settings-ru.json",(@{exit=$p.ExitCode;stdout=$out;stderr=$err}|ConvertTo-Json))
exit $p.ExitCode
