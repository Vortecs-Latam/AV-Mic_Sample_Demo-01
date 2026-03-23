using System;
using System.Runtime.InteropServices;

namespace Mic_Sample_Demo_01.Platforms.Android.NativeBridge;

    internal static class WebRtcVadNative
    {
        private const string LibraryName = "webrtcvad_bridge";

        [DllImport(LibraryName, EntryPoint = "vad_create", CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr Create(int mode);

        [DllImport(LibraryName, EntryPoint = "vad_destroy", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void Destroy(IntPtr handle);

        [DllImport(LibraryName, EntryPoint = "vad_process_frame", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int ProcessFrame(
            IntPtr handle,
            int sampleRate,
            IntPtr pcmFrame,
            int frameLengthSamples);

        [DllImport(LibraryName, EntryPoint = "vad_valid_rate_and_frame_length", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int ValidRateAndFrameLength(
            int sampleRate,
            int frameLengthSamples);
    }