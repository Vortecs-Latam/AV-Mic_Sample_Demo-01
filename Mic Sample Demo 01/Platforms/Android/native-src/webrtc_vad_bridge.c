#include "webrtc_vad_bridge.h"
#include <stdlib.h>

#include "webrtc/common_audio/vad/include/webrtc_vad.h"

void* vad_create(int mode)
{
    VadInst* handle = WebRtcVad_Create();
    if (handle == NULL)
        return NULL;

    if (WebRtcVad_Init(handle) != 0)
    {
        WebRtcVad_Free(handle);
        return NULL;
    }

    if (WebRtcVad_set_mode(handle, mode) != 0)
    {
        WebRtcVad_Free(handle);
        return NULL;
    }

    return (void*)handle;
}

void vad_destroy(void* handle)
{
    if (handle != NULL)
        WebRtcVad_Free((VadInst*)handle);
}

int vad_process_frame(
    void* handle,
    int sample_rate,
    const short* pcm_frame,
    int frame_length_samples)
{
    if (handle == NULL || pcm_frame == NULL)
        return -1;

    return WebRtcVad_Process(
        (VadInst*)handle,
        sample_rate,
        pcm_frame,
        frame_length_samples);
}

int vad_valid_rate_and_frame_length(
    int sample_rate,
    int frame_length_samples)
{
    return WebRtcVad_ValidRateAndFrameLength(sample_rate, frame_length_samples);
}