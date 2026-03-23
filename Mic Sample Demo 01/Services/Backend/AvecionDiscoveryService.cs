using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;

namespace Mic_Sample_Demo_01.Services.Backend
{
    public sealed class AvecionDiscoveryService : IAvecionDiscoveryService
    {
        private readonly HttpClient _http;
        private readonly ILogger<AvecionDiscoveryService> _log;

        public AvecionDiscoveryService(HttpClient http, ILogger<AvecionDiscoveryService> log)
        {
            _http = http;
            _log = log;
        }

        public async Task<AvecionAimEndpoint> ResolveAsync(
            string imageName,
            CancellationToken ct = default)
        {
            var info = await _http.GetFromJsonAsync<NodeManagerInfoResponse>("/info", cancellationToken: ct)
                       ?? throw new InvalidOperationException("Node Manager /info returned no data.");

            var aim = info.Aim?.Aims?
                .FirstOrDefault(x => x.ImageName == imageName);

            if (aim is null)
                throw new InvalidOperationException($"{imageName} not found.");

            _log.LogInformation(
                "AIM resolved: {Image} → Slot={Slot}, Port={Port}",
                imageName, aim.Slot, aim.Port);

            return new AvecionAimEndpoint(
                ImageName: imageName,
                Slot: aim.Slot,
                Port: aim.Port,
                BasePath: $"/aim/{aim.Slot}"
            );
        }
    }
}
