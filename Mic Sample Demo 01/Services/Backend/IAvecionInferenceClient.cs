using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Services.Backend
{
    public interface IAvecionInferenceClient
    {
        Task<InferenceResultEnvelope> InferAsync(
            AvecionAimEndpoint endpoint,
            YAMNetInferRequest request,
            CancellationToken ct = default);
    }
}
