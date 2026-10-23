/* Run the existing settings probe in the exact game's 32-bit Unity Mono.
 * This does not load native scenes or invoke game constructors. */
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
typedef void (__cdecl *set_dirs_fn)(const char *,const char *);
typedef void (__cdecl *set_path_fn)(const char *);
typedef void *(__cdecl *init_fn)(const char *,const char *);
typedef void *(__cdecl *open_fn)(void *,const char *);
typedef int (__cdecl *exec_fn)(void *,void *,int,char **);
int main(int argc,char **argv) {
 if(argc<4){fprintf(stderr,"Managed directory, probe EXE, probe arguments required\n");return 2;}
 char dll[4096];if(strlen(argv[1])+32>=sizeof(dll))return 2;
 strcpy(dll,argv[1]);char *last=strrchr(dll,'\\');if(!last)return 2;*last=0;strcat(dll,"\\Mono\\mono.dll");
 HMODULE lib=LoadLibraryA(dll);if(!lib){fprintf(stderr,"Cannot load native Mono: %lu\n",GetLastError());return 3;}
 set_dirs_fn dirs=(set_dirs_fn)(void *)GetProcAddress(lib,"mono_set_dirs");
 set_path_fn path=(set_path_fn)(void *)GetProcAddress(lib,"mono_set_assemblies_path");
 init_fn init=(init_fn)(void *)GetProcAddress(lib,"mono_jit_init_version");
 open_fn open=(open_fn)(void *)GetProcAddress(lib,"mono_domain_assembly_open");
 exec_fn execute=(exec_fn)(void *)GetProcAddress(lib,"mono_jit_exec");
 if(!dirs || !path || !init || !open || !execute)return 4;
 path(argv[1]);dirs(argv[1],argv[1]);
 void *domain=init("WindowsSettingsProbe","v2.0.50727");if(!domain)return 5;
 void *assembly=open(domain,argv[2]);if(!assembly)return 6;
 return execute(domain,assembly,argc-2,argv+2);
}
