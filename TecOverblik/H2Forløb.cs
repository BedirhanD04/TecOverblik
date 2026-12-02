using System;
using System.Collections.Generic;
using System.Text;

namespace TecOverblik
{
    internal sealed class H2Forløb : Hovedforloeb
    {
        public H2Forløb(int hovedforløbId, TecRepository repo, HovedforløbData data)
         : base("H2", hovedforløbId, repo, data)
        {
        }

        public override void AddStudent(Elev elev, Fag fag)
        {
            if (!_fag.Contains(fag))                       // Tilføj ikke elever til et fag på et andet hovedforløb
                throw new ArgumentException("Faget tilhører ikke H2.", nameof(fag));

            _repo.TilføjElev(_hovedforløbId, fag.Navn, elev);

            GenindlæsFraDatabase();                             // Opdater listerne med aktuelle data

        }
        public override bool DeleteStudent(Elev elev)
        {
            bool slettet = _repo.SletElev(_hovedforløbId, elev);   // førdte db
            GenindlæsFraDatabase();                                // listeleri yenile
            return slettet;
        }

        public override SøgeResultat GetData(Søgekriterie kriterie, string soegeord)
           => _repo.HentSøgeResultat(_hovedforløbId, kriterie, soegeord);


    }
}