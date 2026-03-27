#include <stdio.h>
#include <stdlib.h>

#if defined(__ANDROID__)
#include <android/log.h>
#endif

void rtc_FatalMessage(const char* file, int line, const char* msg)
{
#if defined(__ANDROID__)
    __android_log_print(
        ANDROID_LOG_ERROR,
        "webrtcvad_bridge",
        "Fatal WebRTC check at %s:%d - %s",
        file ? file : "(null)",
        line,
        msg ? msg : "(null)");
#else
    fprintf(
        stderr,
        "Fatal WebRTC check at %s:%d - %s\n",
        file ? file : "(null)",
        line,
        msg ? msg : "(null)");
#endif

    abort();
}