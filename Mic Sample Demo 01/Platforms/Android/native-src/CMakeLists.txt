cmake_minimum_required(VERSION 3.22.1)

project(webrtcvad_bridge C)

add_library(
    webrtcvad_bridge
    SHARED
    webrtc_vad_bridge.c
    webrtc_rtc_check_stub.c

    third_party/webrtc/common_audio/vad/webrtc_vad.c
    third_party/webrtc/common_audio/vad/vad_core.c
    third_party/webrtc/common_audio/vad/vad_filterbank.c
    third_party/webrtc/common_audio/vad/vad_gmm.c
    third_party/webrtc/common_audio/vad/vad_sp.c
    #third_party/webrtc/common_audio/vad/vad_unittest.c
    third_party/webrtc/common_audio/signal_processing/complex_bit_reverse.c
    third_party/webrtc/common_audio/signal_processing/complex_fft.c
    third_party/webrtc/common_audio/signal_processing/cross_correlation.c
    third_party/webrtc/common_audio/signal_processing/division_operations.c
    third_party/webrtc/common_audio/signal_processing/downsample_fast.c
    third_party/webrtc/common_audio/signal_processing/energy.c
    third_party/webrtc/common_audio/signal_processing/get_scaling_square.c
    third_party/webrtc/common_audio/signal_processing/min_max_operations.c
    third_party/webrtc/common_audio/signal_processing/resample_48khz.c
    third_party/webrtc/common_audio/signal_processing/resample_by_2_internal.c
#   third_party/webrtc/common_audio/signal_processing/resample_by_2.c
    third_party/webrtc/common_audio/signal_processing/resample_fractional.c
    third_party/webrtc/common_audio/signal_processing/spl_init.c
    third_party/webrtc/common_audio/signal_processing/spl_inl.c
    third_party/webrtc/common_audio/signal_processing/spl_sqrt.c
    third_party/webrtc/common_audio/signal_processing/vector_scaling_operations.c
)

target_include_directories(
    webrtcvad_bridge
    PRIVATE
    ${CMAKE_CURRENT_SOURCE_DIR}
    ${CMAKE_CURRENT_SOURCE_DIR}/third_party
)

target_compile_definitions(
    webrtcvad_bridge
    PRIVATE
    WEBRTC_POSIX
)

find_library(log-lib log)

target_link_libraries(
    webrtcvad_bridge
    ${log-lib}
)