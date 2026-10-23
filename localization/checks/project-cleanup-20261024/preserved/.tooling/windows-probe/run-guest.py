import base64,subprocess,sys
from pathlib import Path
code=Path(sys.argv[1]).read_text()
raise SystemExit(subprocess.run(['prlctl','exec','Windows 11','powershell.exe','-NoLogo','-NoProfile','-NonInteractive','-EncodedCommand',base64.b64encode(code.encode('utf-16le')).decode()]).returncode)
