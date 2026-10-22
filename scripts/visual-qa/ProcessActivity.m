// Disposable capture process only. No UI activation, system defaults or sleep
// configuration. The activity ends with this exact process.
#import <Foundation/Foundation.h>
#include <unistd.h>
#include <fcntl.h>
#include <stdio.h>
static id captureActivity;
__attribute__((constructor)) static void beginCaptureActivity(void) {
    const char *root=getenv("POLICE_PROBE_DIR");
    if(root) {
        char path[4096];snprintf(path,sizeof(path),"%s/qa-process-activity-entered.txt",root);
        int fd=open(path,O_WRONLY|O_CREAT|O_EXCL,0600);if(fd>=0){dprintf(fd,"pid=%d\nstage=constructor-entered\n",getpid());close(fd);}
    }
    @autoreleasepool {
        captureActivity=[[NSProcessInfo processInfo]
            beginActivityWithOptions:NSActivityUserInitiatedAllowingIdleSystemSleep
            reason:@"VN Revival native screenshot capture"];
        if(root) {
            NSString *path=[[NSString stringWithUTF8String:root] stringByAppendingPathComponent:@"qa-process-activity.txt"];
            NSString *value=[NSString stringWithFormat:@"pid=%d\nactivityActive=%@\npolicy=user-initiated-allowing-idle-system-sleep\n",[[NSProcessInfo processInfo] processIdentifier],captureActivity ? @"True" : @"False"];
            [value writeToFile:path atomically:YES encoding:NSUTF8StringEncoding error:nil];
        }
    }
}
__attribute__((destructor)) static void endCaptureActivity(void) {
    @autoreleasepool {if(captureActivity)[[NSProcessInfo processInfo] endActivity:captureActivity];captureActivity=nil;}
}
