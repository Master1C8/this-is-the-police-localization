#include <dlfcn.h>
#include <stdio.h>
#include <stdlib.h>

// Read-only culture probe using the game's own legacy Mono and core library.
// No game assembly, player profile, Unity scene or native UI is initialized.
int main(int argc,char **argv) {
    if(argc<5)return 2;
    void *library=dlopen(argv[1],RTLD_NOW|RTLD_GLOBAL);
    if(!library){fprintf(stderr,"%s\n",dlerror());return 3;}
    void (*set_path)(const char*)=dlsym(library,"mono_set_assemblies_path");
    void (*set_dirs)(const char*,const char*)=dlsym(library,"mono_set_dirs");
    void *(*init)(const char*,const char*)=dlsym(library,"mono_jit_init_version");
    void *(*open)(void*,const char*)=dlsym(library,"mono_domain_assembly_open");
    int (*execute)(void*,void*,int,char**)=dlsym(library,"mono_jit_exec");
    if(!set_path||!set_dirs||!init||!open||!execute)return 4;
    set_path(argv[2]);set_dirs(argv[2],argv[2]);
    void *domain=init("LocaleCultureProbe","v2.0.50727");
    if(!domain)return 5;
    void *assembly=open(domain,argv[3]);if(!assembly)return 6;
    return execute(domain,assembly,argc-3,argv+3);
}
