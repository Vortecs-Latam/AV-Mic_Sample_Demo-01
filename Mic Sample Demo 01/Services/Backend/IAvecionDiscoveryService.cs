using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Services.Backend
{
    public interface IAvecionDiscoveryService
    {
        Task<string> ResolveAsync(string imageName, Action<string>? report, CancellationToken ct = default);
        Task<bool> CheckHealthAsync(string inferUrl, Action<string>? report = null, CancellationToken ct = default);
    }
}
