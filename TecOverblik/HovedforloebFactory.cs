using System;
using System.Collections.Generic;
using System.Text;

namespace TecOverblik
{

    internal static class HovedforloebFactory
    {

        public static IHovedforloeb Opret(HovedforløbInfo hf, TecRepository repo)
        {
            HovedforløbData data = repo.HentData(hf.HovedforløbId);
            return hf.Navn switch
            {
                "H1" => new H1Forløb(hf.HovedforløbId, repo, data),
                "H2" => new H2Forløb(hf.HovedforløbId, repo, data),
                _ => throw new ArgumentException("Ukendt hovedforløb: " + hf.Navn, nameof(hf))
            };
        }
    }
}
