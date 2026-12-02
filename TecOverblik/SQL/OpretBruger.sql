-- Login findes på SERVER-niveau. IF NOT EXISTS gør, at scriptet kan køres igen, selv om login'en allerede findes
-- (når man sletter en database, slettes login'en IKKE med)
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'TecBruger')
    CREATE LOGIN TecBruger WITH PASSWORD = 'Koltuk7766'; --Adgangskoden står i klar tekst i filen: Acceptabelt til en opgave,
                                                         --men i et rigtigt projekt lægger man ikke adgangskoder ind i kildekoden

-- User findes på DATABASE-niveau og kobles til login'en (dette script køres mod TecOverblik)
CREATE USER TecBruger FOR LOGIN TecBruger;

-- Kun de rettigheder, brugeren har brug for (princippet om mindste rettigheder)
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::dbo TO TecBruger;