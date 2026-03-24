using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;

public interface IAudioPlaybackService
{
    Task PlayFileAsync(string filePath, CancellationToken ct = default);
    Task StopAsync();
}
