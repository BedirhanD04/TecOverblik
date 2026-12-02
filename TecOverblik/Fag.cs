using System;
using System.Collections.Generic;
using System.Text;

namespace TecOverblik
{
    internal sealed class Fag
    {
        public string Navn { get; } // NOT NULL, sadece get
        public Underviser Underviser { get; }

        // private: dışarıdan doğrudan Add/Remove yapılamaz (kapsülleme)
        // List<Elev>? = soru işareti: liste null olabilir (ödev: NULLABLE)
        private List<Elev>? _elever;

        public Fag(string navn, Underviser underviser, List<Elev>? elever = null)
        {
            if(string.IsNullOrWhiteSpace(navn))
                throw new ArgumentException("Navn må ikke være tomt.", nameof(navn));

            Navn = navn.Trim();
            Underviser = underviser ?? throw new ArgumentNullException(nameof(underviser)); // null ise hata fırlat
            _elever = elever is null ? null : new List<Elev>(elever); // KOPYA al, dışarıdaki liste sonradan bozmasın
        }

        // IReadOnlyList: dışarı sadece okuma izni verir. Sonuç null olabilir
        public IReadOnlyList<Elev>? Elever => _elever;


    }
}
