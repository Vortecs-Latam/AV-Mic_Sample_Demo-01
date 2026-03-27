using System;
using System.Collections.Generic;
using System.Text;

namespace Mic_Sample_Demo_01.Services.Backend
{
    public sealed record AvecionAimEndpoint(
     string ImageName,
     int Slot,
     int Port,
     string BasePath // "/aim/{slot}"
 );
}
