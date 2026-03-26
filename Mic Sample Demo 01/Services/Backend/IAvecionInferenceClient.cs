using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Services.Backend
{
    public interface IAvecionInferenceClient
    {
        Task<string> InferAsync(
                    string endpoint,
                    YAMNetInferRequest request,
                    Action<string>? report = null,
                    CancellationToken ct = default);
    }
}
