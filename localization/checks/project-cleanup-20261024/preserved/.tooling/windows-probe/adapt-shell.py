from pathlib import Path
base=Path('/Users/antonkrutov/Desktop/StardewTranslationInstaller/Windows');out=Path('installer/Windows')
s=(base/'StardewTranslationInstaller.c').read_text()
s=s.replace('#define WM_INSTALL_FINISHED','#include "languages.h"\n#define ID_LANGUAGE 1004\nstatic HWND languageMenu;\nstatic int languageIndex;\n#define WM_INSTALL_FINISHED')
s=s.replace('VN Revival Languages for Stardew Valley','VN Revival Languages for This Is the Police').replace('Installing SMAPI, Content Patcher, and all VN Revival languages…','Installing all VN Revival languages…').replace('Stardew Valley','This Is the Police').replace('StardewModdingAPI.exe','Police.exe').replace('SMAPI was not found.','The localized game was not found.').replace('SMAPI could not start This Is the Police.','The localized game could not start.').replace('Stardew','Police')
s=s.replace('static void showInstallingState(void) {','static void showInstallingState(void) {\n    EnableWindow(languageMenu, FALSE);')
s=s.replace('static void showSuccessState(void) {','static void showSuccessState(void) {\n    ShowWindow(languageMenu, SW_SHOW);\n    EnableWindow(languageMenu, TRUE);')
s=s.replace(' -GamePath \\"%ls\\"",',' -GamePath \\"%ls\\" -Locale %ls",') if False else s
s=s.replace(' -GamePath \\"%ls\\"',' -GamePath \\"%ls\\"') if False else s
s=s.replace('selectedGamePath\n        );','selectedGamePath, languageCodes[languageIndex]\n        );')
s=s.replace('gamePathFile\n        );','gamePathFile, languageCodes[languageIndex]\n        );')
lines=s.splitlines()
for i,line in enumerate(lines):
 if 'L"\\\"%ls\\\" -NoLogo' in line:
  lines[i]=line[:-2]+' -Locale %ls",'
s='\n'.join(lines)+'\n'
s=s.replace('38, 185, 180, 40','38, 230, 180, 40').replace('38, 236, 500, 26','38, 288, 500, 26').replace('const int height = 330','const int height = 385')
s=s.replace('            PostMessageW(window, WM_APP, 0, 0);','''            languageMenu = CreateWindowW(L"COMBOBOX", NULL, WS_CHILD | CBS_DROPDOWNLIST | WS_VSCROLL,
                38, 178, 500, 400, window, (HMENU)ID_LANGUAGE, NULL, NULL);
            setControlFont(languageMenu);
            WCHAR state[MAX_PATH * 4], saved[64] = {0};
            if (SHGetFolderPathW(NULL, CSIDL_LOCAL_APPDATA, NULL, 0, state) == S_OK) {
                wcscat(state, L"\\\\VNRevival\\\\ThisIsThePolice\\\\selected-locale.txt");
                if (readUtf8File(state, saved, _countof(saved))) {
                    for (int i = 0; i < LANGUAGE_COUNT; i++) if (wcscmp(saved, languageCodes[i]) == 0) languageIndex = i;
                }
            }
            for (int i = 0; i < LANGUAGE_COUNT; i++) SendMessageW(languageMenu, CB_ADDSTRING, 0, (LPARAM)languageNames[i]);
            SendMessageW(languageMenu, CB_SETCURSEL, languageIndex, 0);
            PostMessageW(window, WM_APP, 0, 0);''')
s=s.replace('            switch (LOWORD(wParam)) {','''            if (LOWORD(wParam) == ID_LANGUAGE && HIWORD(wParam) == CBN_SELCHANGE) {
                languageIndex = (int)SendMessageW(languageMenu, CB_GETCURSEL, 0, 0);
                startInstallation(window);
                return 0;
            }
            switch (LOWORD(wParam)) {''')
(out/'PoliceTranslationInstaller.c').write_text(s)
for name in ['Installer.rc','Installer.manifest']:
 s=(base/name).read_text().replace('Stardew Valley','This Is the Police').replace('Stardew Translation Installer','Police Translation Installer').replace('StardewTranslationInstaller','PoliceTranslationInstaller')
 (out/name).write_text(s)
