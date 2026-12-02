using System;
using System.Collections.Generic;
using System.Text;

namespace TecOverblik
{
    // sealed: bundan kimse türemesin. ": Hovedforloeb" = ortak kodu miras al
    internal sealed class H1Forløb : Hovedforloeb
    {
        public H1Forløb(int hovedforløbId, TecRepository repo, HovedforløbData data)
       : base("H1", hovedforløbId, repo, data)
        {
        }

        // override: base'deki abstract metodun H1'e özel yazılışı (polimorfizm)
        public override void AddStudent(Elev elev, Fag fag)
        {
            if (!_fag.Contains(fag))  // Tilføj ikke elever til et fag på et andet hovedforløb
                throw new ArgumentException("Faget tilhører ikke H1.", nameof(fag));

            _repo.TilføjElev(_hovedforløbId, fag.Navn, elev); // først db 
            GenindlæsFraDatabase();                             // Opdater listerne med aktuelle data
        }

        public override bool DeleteStudent(Elev elev)
        {
            bool slettet = _repo.SletElev(_hovedforløbId, elev);   // først db
            GenindlæsFraDatabase();                                // listeleri yenile
            return slettet;
        }

        public override SøgeResultat GetData(Søgekriterie kritere, string søgeord)
            => _repo.HentSøgeResultat(_hovedforløbId, kritere, søgeord);








    }
}
