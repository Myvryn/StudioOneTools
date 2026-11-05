// Universal launcher for a .NET app that ships one self-contained runtime per
// architecture (Contents/Resources/arm64/ and x64/; codesign treats subfolders of Contents/MacOS as nested code). .NET framework
// assemblies are pre-compiled per architecture, so a single lipo-merged folder
// cannot work. This stub is built as a universal Mach-O; each slice execs the
// apphost for its own architecture (so an Intel Mac, or Rosetta, gets x64).
// Compile with -DAPPHOST='"<apphost file name>"'.
#include <mach-o/dyld.h>
#include <libgen.h>
#include <limits.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <unistd.h>

#ifndef APPHOST
#error "define APPHOST"
#endif
#if defined(__arm64__)
#define SUBDIR "arm64"
#else
#define SUBDIR "x64"
#endif

int main(int argc, char **argv) {
    (void)argc;
    char raw[PATH_MAX];
    uint32_t sz = sizeof raw;
    if (_NSGetExecutablePath(raw, &sz) != 0) return 127;
    char real[PATH_MAX];
    if (!realpath(raw, real)) return 127;
    char *dir = dirname(real);
    char target[PATH_MAX];
    snprintf(target, sizeof target, "%s/../Resources/" SUBDIR "/" APPHOST, dir);
    argv[0] = target;
    execv(target, argv);
    perror("launcher: exec failed");
    return 127;
}
