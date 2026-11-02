#include "../Windows/PoliceTranslationInstaller.c"

int wmain(void) {
    WCHAR actual[MAX_PATH * 4], local[MAX_PATH * 4], expected[MAX_PATH * 4];
    if (!prepareGameLogPath(actual, _countof(actual))) return 1;
    if (SHGetFolderPathW(NULL, CSIDL_LOCAL_APPDATA, NULL, SHGFP_TYPE_CURRENT, local) != S_OK) return 2;
    swprintf(expected, _countof(expected), L"%ls\\VNRevival\\ThisIsThePolice\\game.log", local);
    if (wcscmp(actual, expected)) return 3;
    WCHAR tooSmall[MAX_PATH * 4];
    if (prepareGameLogPath(tooSmall, wcslen(local) + 1)) return 4;
    wprintf(L"PASS: game log uses current-user LocalAppData; capacity guard rejects short output.\n");
    return 0;
}
