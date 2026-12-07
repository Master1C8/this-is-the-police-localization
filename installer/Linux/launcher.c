/* Open the installer through Ubuntu Files without a terminal. */
#define _POSIX_C_SOURCE 200809L
#include <limits.h>
#include <stdio.h>
#include <string.h>
#include <unistd.h>

int main(int argc, char **argv)
{
    char executable[PATH_MAX];
    ssize_t length = readlink("/proc/self/exe", executable, sizeof(executable) - 1);
    if (length < 0 || (size_t)length == sizeof(executable) - 1)
        return 1;
    executable[length] = '\0';
    char *filename = strrchr(executable, '/');
    if (filename == NULL)
        return 1;
    *filename = '\0';

    char script[PATH_MAX];
    int size = snprintf(script, sizeof(script), "%s/VN Revival/gui.py", executable);
    if (size < 0 || (size_t)size >= sizeof(script))
        return 1;
    if (access(script, R_OK) != 0) {
        size = snprintf(script, sizeof(script), "%s/gui.py", executable);
        if (size < 0 || (size_t)size >= sizeof(script))
            return 1;
    }

    char *arguments[argc + 3];
    arguments[0] = "/usr/bin/python3";
    arguments[1] = "-B";
    arguments[2] = script;
    for (int index = 1; index < argc; index++)
        arguments[index + 2] = argv[index];
    arguments[argc + 2] = NULL;
    execv(arguments[0], arguments);
    perror("Could not start This Is The Police Languages");
    return 1;
}
