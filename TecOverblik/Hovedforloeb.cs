using System;
using System.Collections.Generic;
using System.Text;

namespace TecOverblik
{
    internal abstract class Hovedforloeb : IHovedforloeb
    {
        // protected: sadece bu sınıf ve türeyenler (H1, H2) erişir, menü erişemez
       protected readonly List<Fag> _fag;
       protected readonly List<Underviser> _underviser;
       protected readonly List<Elev> _elev;

        //repository til databaseadgang og dette hovedforløbs ID i databasen
        protected readonly TecRepository _repo;
        protected readonly int _hovedforløbId;
        public string Navn { get; }

        protected Hovedforloeb(string navn, int hovedforløbId, TecRepository repo, HovedforløbData data)
        {
            Navn = navn;
            _hovedforløbId = hovedforløbId;   // Behøves til WHERE f.HovedforløbId = @hfId i forespørgslerne
            _repo = repo;                     // GetData kører SQL herigennem
            _fag = data.FagListe;
            _underviser = data.UnderviserListe;
            _elev = data.ElevListe;
        }



        // Dışarıya salt okunur görünüm
        public IReadOnlyList<Fag> FagListe => _fag.AsReadOnly();
        public IReadOnlyList<Underviser> UnderviserListe => _underviser.AsReadOnly();
        public IReadOnlyList<Elev> ElevListe => _elev.AsReadOnly();

        // abstract: gövde YOK, her hovedforløb kendi versiyonunu yazmak ZORUNDA (ödev şartı)
        public abstract void AddStudent(Elev elev, Fag fag);
        public abstract bool DeleteStudent(Elev elev);
        public abstract SøgeResultat GetData(Søgekriterie kritere, string søgeord);



        // Genindlæser listerne fra databasen: så hukommelsen og databasen forbliver synkroniserede efter tilføjelse/sletning
        protected void GenindlæsFraDatabase()
        {
            HovedforløbData data = _repo.HentData(_hovedforløbId);
            _fag.Clear();
            _fag.AddRange(data.FagListe);
            _underviser.Clear();
            _underviser.AddRange(data.UnderviserListe);
            _elev.Clear();
            _elev.AddRange(data.ElevListe);
        }



    }
}
