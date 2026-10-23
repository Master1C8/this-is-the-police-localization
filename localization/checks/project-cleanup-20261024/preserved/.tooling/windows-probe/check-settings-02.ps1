$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$repo='\\Mac\Home\Desktop\This is police'
$info=[Diagnostics.ProcessStartInfo]::new('C:\Windows\Temp\PoliceLaunchLanguageProbe.exe')
$info.Arguments='"'+$repo+'\localization\candidates\windows-installer-20261023-01\build\ru" 1000'
$info.UseShellExecute=$false;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$p=[Diagnostics.Process]::Start($info);$out=$p.StandardOutput.ReadToEnd();$err=$p.StandardError.ReadToEnd();$p.WaitForExit()
[IO.File]::WriteAllText("$repo\.tooling\windows-probe\settings-ru-result.json",(@{exit=$p.ExitCode;stdout=$out;stderr=$err}|ConvertTo-Json))
exit $p.ExitCode
