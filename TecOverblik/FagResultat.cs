using System;
using System.Collections.Generic;
using System.Text;

namespace TecOverblik
{
    // Bir fag'ın o anki halinin DEĞİŞTİRİLEMEZ kopyası
    internal sealed record FagResultat
    {
        public string Fagnavn { get; } // sadece get: immutable
        public Underviser Underviser { get; }
        public IReadOnlyList<Elev> Elever { get; }  // salt okunur liste


        // Veritabanından gelen parçalardan DTO üretir (Fag nesnesine ihtiyaç duymaz)
        public FagResultat(string fagnavn, Underviser underviser, IEnumerable<Elev> elever)
        {
            Fagnavn = fagnavn;
            Underviser = underviser;

            var kopi = new List<Elev>(elever); // kopya: dışarıdaki liste sonradan değişse de DTO değişmez
            kopi.Sort();
            Elever = kopi.AsReadOnly();
        }
    }
}
