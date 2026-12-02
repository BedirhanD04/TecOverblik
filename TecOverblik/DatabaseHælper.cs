using Microsoft.Data.SqlClient;  
using Microsoft.Extensions.Configuration; //Til appsettings.json
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace TecOverblik
{
    internal sealed class DatabaseHælper
    {
        private readonly string _masterConnectionString;
        private readonly string _tecConnectionString;
        private readonly string _databaseNavn;
        private readonly string _brugerConnectionString;   // begrænset bruger: til applikationens daglige drift

        public string BrugerConnectionString => _brugerConnectionString; 

        public DatabaseHælper(){

            // Læser appsettings.json fra mappen ved siden af exe-filen (det var derfor, "Copy if newer" var nødvendig)
            IConfiguration config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)//søgemappe
                .AddJsonFile("appsettings.json", optional: false) // if the file not exist throw fejl
                .Build();                                   //læs indstillingerne og opret objektet

            // ?? throw: hvis indstillingen ikke findes, skal programmet ikke fortsætte lydløst, men give en tydelig fejl
            _masterConnectionString = config.GetConnectionString("Master")
                ?? throw new InvalidOperationException("Connection string 'Master' mangler i appsettings.json.");
            _tecConnectionString = config.GetConnectionString("Tec")
                ?? throw new InvalidOperationException("Connection string 'Tec' mangler i appsettings.json.");
            _brugerConnectionString = config.GetConnectionString("TecBruger")
                ?? throw new InvalidOperationException("Connection string 'TecBruger' mangler i appsettings.json.");

            // Henter databasenavnet fra connection string'en i stedet for at skrive det for anden gang (single source)
            _databaseNavn = new SqlConnectionStringBuilder(_tecConnectionString).InitialCatalog;
        }

        private bool DatabaseFinder()
        {
            // using: forbindelsen lukkes automatisk, når blokken slutter – selv hvis der opstår en fejl
            using var forbindelse = new SqlConnection(_masterConnectionString);
            forbindelse.Open();   //åben connection

            // @navn er en PARAMETER: værdien sættes ikke ind i SQL-teksten, men sendes separat
            using var kommando = new SqlCommand(
            "SELECT COUNT(*) FROM sys.databases WHERE name = @navn", forbindelse);
            kommando.Parameters.AddWithValue("@navn", _databaseNavn);

            // ExecuteScalar: henter den ENE værdi (første række, første kolonne), som forespørgslen returnerer
            return (int)kommando.ExecuteScalar()! > 0;           // findes, hvis der er 1 eller flere
        }

        public void SikrDatabase()
        {
            if (DatabaseFinder())                    
                return;

            KørSqlFil("SQL/OpretDatabase.sql", _masterConnectionString);
            KørSqlFil("SQL/OpretTabeller.sql", _tecConnectionString);
            KørSqlFil("SQL/OpretBruger.sql", _tecConnectionString);
            IndsætTestData();
        }

        // Læser .sql-filen og kører den mod den angivne forbindelse
        private static void KørSqlFil(string relativSti, string connectionString)
        {
            // AppContext.BaseDirectory: exe-filens mappe (det var derfor, "Copy if newer" var nødvendig)
            string sti = Path.Combine(AppContext.BaseDirectory, relativSti);
            string sql = File.ReadAllText(sti);

            using var forbindelse = new SqlConnection(connectionString);
            forbindelse.Open();

            using var kommando = new SqlCommand(sql, forbindelse);
            kommando.ExecuteNonQuery();                // Til kommandoer som CREATE, der ikke returnerer data

        }

        //Tek bir transaction içinde tüm test verisini ekler: ya hepsi girer, ya hiçbiri
        private void IndsætTestData()
        {
            new TestData();
            using var forbindelse = new SqlConnection(_tecConnectionString);
            forbindelse.Open();

            using var transaktion = forbindelse.BeginTransaction();
            try
            {
                // Prototipteki listeleri OLDUĞU GİBİ kullanıyoruz (ödev: veriyi yeniden yazma)
                IndsætHovedforløb(forbindelse, transaktion, "H1", TestData.H1FagList, TestData.H1UnderviserList, TestData.H1ElevList);
                IndsætHovedforløb(forbindelse, transaktion, "H2", TestData.H2FagList, TestData.H2UnderviserList, TestData.H2ElevList);
                transaktion.Commit();      // her şey başarılı: kalıcı yap
            }
            catch
            {
                transaktion.Rollback();    // hata: yapılan her şeyi geri al
                throw;                     // hatayı yutma, yukarıya ilet
            }
        }


        // Bir hovedforløb'un tüm verisini sırayla ekler (sıra FK'lar yüzünden önemli)
        private static void IndsætHovedforløb(SqlConnection f, SqlTransaction t, string navn,
            List<Fag> fagListe, List<Underviser> undervisere, List<Elev> elever)
        {
            //  Hovedforløb: OUTPUT INSERTED.Id ile veritabanının verdiği yeni ID'yi geri alırız
            int hfId = IndsætOgHentId(f, t, "INSERT INTO Hovedforløb (Navn) OUTPUT INSERTED.HovedforløbId VALUES (@navn)",
                new SqlParameter("@navn", navn));

            //  Underviser: nesne -> ID eşleşmesini sözlükte tutarız, Fag eklerken lazım olacak
            var underviserIds = new Dictionary<Underviser, int>();
            foreach(Underviser u in undervisere)
            {
                underviserIds[u] = IndsætOgHentId(f, t,
                    "INSERT INTO Underviser (Fornavn, Efternavn, Fødselsdato) OUTPUT INSERTED.UnderviserId VALUES (@fornavn, @efternavn, @dato)",
                    new SqlParameter("@fornavn", u.Fornavn),
                    new SqlParameter("@efternavn", u.Efternavn),
                    DatoParameter(u.Fødselsdato));
            }

            //elev
            var elevIds = new Dictionary<Elev, int>();
            foreach(Elev e in elever)
            {
                elevIds[e] = IndsætOgHentId(f, t,
                   "INSERT INTO Elev (Fornavn, Efternavn, Fødselsdato) OUTPUT INSERTED.ElevId VALUES (@fornavn, @efternavn, @dato)",
                   new SqlParameter("@fornavn", e.Fornavn),
                   new SqlParameter("@efternavn", e.Efternavn),
                   DatoParameter(e.Fødselsdato));
            }

            //Fag ve Tilmelding: artık hem öğretmen hem öğrenci ID'leri elimizde
            foreach(Fag fag in fagListe)
            {
                int fagId = IndsætOgHentId(f, t, "INSERT INTO Fag (Navn, HovedforløbId, UnderviserId) OUTPUT INSERTED.FagId VALUES (@navn, @hfId, @uId)",
                    new SqlParameter("@navn", fag.Navn),
                    new SqlParameter("@hfId", hfId),
                    new SqlParameter("@uId", underviserIds[fag.Underviser]));

                // fag.Elever null olabilir (Projektstyring): o zaman boş liste say, hiç Tilmelding eklenmez
                foreach(Elev e in fag.Elever ?? Enumerable.Empty<Elev>())
                {
                    KørKommando(f, t,
                        "INSERT INTO Tilmelding (ElevId, FagId) VALUES (@eId, @fId)",
                        new SqlParameter("@eId", elevIds[e]),
                        new SqlParameter("@fId", fagId));
                }

            }

        }

        // INSERT çalıştırır ve OUTPUT ile dönen yeni ID'yi verir (ExecuteScalar: tek değer)
        private static int IndsætOgHentId(SqlConnection f, SqlTransaction t, string sql, params SqlParameter[] parametre)
        {
            using var kommando = new SqlCommand(sql, f, t); // t: komutu transaction'a bağlar
            kommando.Parameters.AddRange(parametre);
              return (int)kommando.ExecuteScalar()!;
        }

        // Değer döndürmeyen komut (burada Tilmelding INSERT'i): ExecuteNonQuery
        private static void KørKommando(SqlConnection f, SqlTransaction t, string sql, params SqlParameter[] parametre)
        {
            using var kommando = new SqlCommand(sql, f, t);
            kommando.Parameters.AddRange(parametre);
            kommando.ExecuteNonQuery();
        }

        // DateOnly'yi SQL DATE parametresine çevirir (ADO.NET'e tipi açıkça söylüyoruz)
        private static SqlParameter DatoParameter(DateOnly dato) =>
            new SqlParameter("@dato", SqlDbType.Date) { Value = dato.ToDateTime(TimeOnly.MinValue) };
    }
}
    

