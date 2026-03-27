using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Services.Backend
{
    public interface IAudioUploadService
    {
        Task<InferenceResultEnvelope> UploadAsync(
            FilteredAudioSample sample,
            string deviceId,
            CancellationToken ct = default);
    }
}
