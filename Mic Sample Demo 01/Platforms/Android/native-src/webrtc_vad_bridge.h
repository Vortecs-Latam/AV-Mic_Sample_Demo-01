#pragma once

#ifdef __cplusplus
extern "C" {
#endif

    void* vad_create(int mode);
    void vad_destroy(void* handle);

    int vad_process_frame(
        void* handle,
        int sample_rate,
        const short* pcm_frame,
        int frame_length_samples);

    int vad_valid_rate_and_frame_length(
        int sample_rate,
        int frame_length_samples);

#ifdef __cplusplus
}
#endif