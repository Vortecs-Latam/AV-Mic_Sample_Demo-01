using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Services.Backend
{
    public interface IAvecionDiscoveryService
    {
        Task<AvecionAimEndpoint> ResolveAsync(
            string imageName,
            CancellationToken ct = default);
    }
}
