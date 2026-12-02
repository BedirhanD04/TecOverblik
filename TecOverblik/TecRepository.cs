using System;
using System.Collections.Generic;
using System.Text;
using Dapper;                      // Query<T>-extensionmetoden ligger heri
using Microsoft.Data.SqlClient;

namespace TecOverblik
{
    // DEN ENESTE klasse, der taler med databasen (opgave: alt kald til database skal inkapsuleres i en type)
    internal sealed class TecRepository
    {
        private readonly string _connectionString;

        public TecRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        // Opgave: hovedforløbslisten kommer fra databasen som en List<...>
        public List<HovedforløbInfo> HentHovedforløb()
        {

            using var forbindelse = new SqlConnection(_connectionString);
            // Query<T>: kører SQL'en og oversætter hver række til HovedforløbInfo. Dapper åbner selv forbindelsen
            return forbindelse.Query<HovedforløbInfo>(
                "SELECT HovedforløbId, Navn FROM Hovedforløb ORDER BY Navn").ToList();
        }

        // Midlertidige records, som Dapper læser SQL-rækker ind i: parameternavne matcher kolonnenavne præcist
        // DATE-kolonnen kommer ind som DateTime i C#, vi konverterer til DateOnly herunder
        internal sealed record UnderviserRække(int UnderviserId, string Fornavn, string Efternavn, DateTime Fødselsdato);
        internal sealed record ElevRække(int ElevId, string Fornavn, string Efternavn, DateTime Fødselsdato);
        internal sealed record FagRække(int FagId, string Navn, int UnderviserId);
        internal sealed record TilmeldingRække(int FagId, int ElevId);

        public HovedforløbData HentData(int hovedforløbId)
        {
            using var forbindelse = new SqlConnection(_connectionString);
            var parametre = new { id = hovedforløbId };

            // JOIN: kun lærere, der underviser i fag på dette hovedforløb (DISTINCT: samme person én gang)
            var underviserRækker = forbindelse.Query<UnderviserRække>(@"
                SELECT DISTINCT u.UnderviserId, u.Fornavn, u.Efternavn, u.Fødselsdato
                FROM Underviser u
                JOIN Fag f ON f.UnderviserId = u.UnderviserId
                WHERE f.HovedforløbId = @id", parametre).ToList();

            // JOIN (3 tabeller): elever tilmeldt fag på dette hovedforløb
            var elevRækker = forbindelse.Query<ElevRække>(@"
                SELECT DISTINCT e.ElevId, e.Fornavn, e.Efternavn, e.Fødselsdato
                FROM Elev e
                JOIN Tilmelding t ON t.ElevId = e.ElevId
                JOIN Fag f ON f.FagId = t.FagId
                WHERE f.HovedforløbId = @id", parametre).ToList();

            var fagRækker = forbindelse.Query<FagRække>(@"
                SELECT FagId, Navn, UnderviserId
                FROM Fag
                WHERE HovedforløbId = @id
                ORDER BY FagId", parametre).ToList();

            var tilmeldinger = forbindelse.Query<TilmeldingRække>(@"
                SELECT t.FagId, t.ElevId
                FROM Tilmelding t
                JOIN Fag f ON f.FagId = t.FagId
                WHERE f.HovedforløbId = @id", parametre).ToList();

            // Id -> objekt-dictionaries: en lærer/elev bruges som det SAMME objekt på tværs af flere fag
            var undervisere = underviserRækker.ToDictionary(
                r => r.UnderviserId,
                r => new Underviser(r.Fornavn, r.Efternavn, DateOnly.FromDateTime(r.Fødselsdato)));

            var elever = elevRækker.ToDictionary(
                r => r.ElevId,
                r => new Elev(r.Fornavn, r.Efternavn, DateOnly.FromDateTime(r.Fødselsdato)));

            // For hvert fag: hent underviseren fra dictionary'en, find eleverne ud fra Tilmelding-rækkerne
            var fagListe = fagRækker.Select(fr => new Fag(
                fr.Navn,
                undervisere[fr.UnderviserId],
                tilmeldinger.Where(t => t.FagId == fr.FagId).Select(t => elever[t.ElevId]).ToList()
            )).ToList();

            var underviserListe = undervisere.Values.ToList();
            underviserListe.Sort();

            var elevListe = elever.Values.ToList();
            elevListe.Sort();

            return new HovedforløbData(fagListe, underviserListe, elevListe);

        }

        // Flad række fra én JOIN-forespørgsel: fag + underviser + (eventuelt) elev
        // Elevkolonner er nullable: LEFT JOIN returnerer NULL for fag uden elever
        internal sealed record FlatRække(
            int FagId, string Fagnavn,
            string UFornavn, string UEfternavn, DateTime UFødselsdato,
            string? EFornavn, string? EEfternavn, DateTime? EFødselsdato
        );

        // Database-modsvarende til GetData: returnerer ALTID ét enkelt SøgeResultat ud fra søgekriteriet
        public SøgeResultat HentSøgeResultat(int hovedforløbId, Søgekriterie kriterie, string søgeord)
        {
            string betingelse = kriterie switch
            {
                Søgekriterie.Fag => "f.Navn = @søgeord",
                Søgekriterie.Underviser => "u.Fornavn + ' ' + u.Efternavn = @søgeord",
                // SUBQUERY: find først den matchende elevs fag, hent derefter ALLE rækker for disse fag
                Søgekriterie.Elev => @"f.FagId IN (
                        SELECT t2.FagId
                        FROM Tilmelding t2
                        JOIN Elev e2 ON e2.ElevId = t2.ElevId
                        WHERE e2.Fornavn + ' ' + e2.Efternavn = @søgeord)",
                _ => throw new ArgumentOutOfRangeException(nameof(kriterie))

            };

            // JOIN: Fag-Underviser. LEFT JOIN: lad også fag uden elever (Projektstyring) blive på listen
            string sql = $@"
                SELECT f.FagId, f.Navn AS Fagnavn,
                       u.Fornavn AS UFornavn, u.Efternavn AS UEfternavn, u.Fødselsdato AS UFødselsdato,
                       e.Fornavn AS EFornavn, e.Efternavn AS EEfternavn, e.Fødselsdato AS EFødselsdato
                FROM Fag f
                JOIN Underviser u ON u.UnderviserId = f.UnderviserId
                LEFT JOIN Tilmelding t ON t.FagId = f.FagId
                LEFT JOIN Elev e ON e.ElevId = t.ElevId
                WHERE f.HovedforløbId = @hfId AND {betingelse}
                ORDER BY f.FagId";

            using var forbindelse = new SqlConnection(_connectionString);
            var rækker = forbindelse.Query<FlatRække>(sql, new { hfId = hovedforløbId, søgeord = søgeord.Trim() }).ToList();

            // Gruppér de flade rækker efter fag: hver gruppe = ét FagResultat
            var fagResultater = rækker
                .GroupBy(r => r.FagId)
                .Select(g =>
                {
                    FlatRække første = g.First();
                    var underviser = new Underviser(første.UFornavn, første.UEfternavn,
                                                    DateOnly.FromDateTime(første.UFødselsdato));

                    var elever = g
                        .Where(r => r.EFornavn is not null)    // LEFT JOIN'den gelen boş öğrenci satırını ele
                        .Select(r => new Elev(r.EFornavn!, r.EEfternavn!,
                                              DateOnly.FromDateTime(r.EFødselsdato!.Value)))
                        .ToList();

                    return new FagResultat(første.Fagnavn, underviser, elever);

                }).ToList();

            return new SøgeResultat(fagResultater.AsReadOnly());
        }

        // Tilføjer eleven til det valgte fag: opretter om nødvendigt en Elev-række og derefter en Tilmelding-række (én transaktion)
        public void TilføjElev(int hovedforløbId, string fagnavn, Elev elev)
        {
            using var forbindelse = new SqlConnection(_connectionString);
            forbindelse.Open(); // Vi åbner forbindelsen manuelt til transaktionen
            using var transaktion = forbindelse.BeginTransaction();

            try
            {
                // Find fagets ID: da parret (Navn, HovedforløbId) er UNIQUE, returneres højst én række
                int? fagId = forbindelse.QuerySingleOrDefault<int?>(
                    "SELECT FagId FROM Fag WHERE Navn = @fagnavn AND HovedforløbId = @hfId",
                    new { fagnavn, hfId = hovedforløbId }, transaktion);

                if(fagId is null)
                    throw new ArgumentException("Faget findes ikke i databasen: " + fagnavn, nameof(fagnavn));

                // Konverterer DateOnly til DateTime: kan sammenlignes med en SQL DATE-kolonne og sendes problemfrit af Dapper
                DateTime fødselsdato = elev.Fødselsdato.ToDateTime(TimeOnly.MinValue);

                // Hvis den samme elev (fornavn + efternavn + fødselsdato) allerede findes fra et andet fag, så brug elevens ID
                int? elevId = forbindelse.QuerySingleOrDefault<int?>(
                    "SELECT ElevId FROM Elev WHERE Fornavn = @Fornavn AND Efternavn = @Efternavn AND Fødselsdato = @fødselsdato",
                    new { elev.Fornavn, elev.Efternavn, fødselsdato }, transaktion);

                // Ellers opret en ny Elev og hent det ID, som databasen tildeler (OUTPUT INSERTED)
                elevId ??= forbindelse.QuerySingle<int>(
                    "INSERT INTO Elev (Fornavn, Efternavn, Fødselsdato) OUTPUT INSERTED.ElevId VALUES (@Fornavn, @Efternavn, @fødselsdato)",
                    new { elev.Fornavn, elev.Efternavn, fødselsdato }, transaktion);

                // Tilknyt eleven til faget
                forbindelse.Execute(
                    "INSERT INTO Tilmelding (ElevId, FagId) VALUES (@elevId, @fagId)",
                    new { elevId, fagId }, transaktion);

                transaktion.Commit();    // Alt lykkedes: gør ændringerne permanente

            }
            catch(SqlException ex) when (ex.Number == 2627)     // 2627 = PRIMARY KEY-overtrædelse: eleven findes allerede i dette fag
            {
                transaktion.Rollback();
                // Menuen fanger allerede InvalidOperationException og viser en rød fejl, så vi kaster samme type
                throw new InvalidOperationException("Eleven er allerede tilmeldt dette fag.");
            }
            catch
            {
                transaktion.Rollback();   // anden fejl: rul alt tilbage
                throw;   // slug ikke fejlen

            }
        }

        // Sletter eleven fra databasen. Tilmelding-rækker fjernes automatisk via ON DELETE CASCADE (opgave: slet fra alle fag)
        // true = noget blev slettet, false = en sådan elev blev ikke fundet

        public bool SletElev(int hovedforløbId, Elev elev)
        {
            using var forbindelse = new SqlConnection(_connectionString);

            DateTime fødselsdato = elev.Fødselsdato.ToDateTime(TimeOnly.MinValue);

            // SUBQUERY: slet kun en elev, der er tilmeldt et fag på DETTE hovedforløb, rør ikke et andet hovedforløb
            int antal = forbindelse.Execute(@"
                DELETE FROM Elev
                WHERE Fornavn = @Fornavn AND Efternavn = @Efternavn AND Fødselsdato = @fødselsdato
                  AND ElevId IN (
                      SELECT t.ElevId
                      FROM Tilmelding t
                      JOIN Fag f ON f.FagId = t.FagId
                      WHERE f.HovedforløbId = @hfId)",
               new { elev.Fornavn, elev.Efternavn, fødselsdato, hfId = hovedforløbId });

            return antal > 0;      // Execute returnerer antallet af påvirkede rækker
        }

    }
}
