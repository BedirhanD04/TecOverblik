-- Hovedforløb (H1, H2). Navn er unikt, så der ikke kan oprettes to H1
CREATE TABLE Hovedforløb (
    HovedforløbId INT IDENTITY(1,1) PRIMARY KEY,   -- IDENTITY: databasen tæller selv op
    Navn NVARCHAR(10) NOT NULL UNIQUE
);

-- Underviser. CHECK sikrer, at en fødselsdato ikke ligger i fremtiden (samme regel som i Person)
CREATE TABLE Underviser (
    UnderviserId INT IDENTITY(1,1) PRIMARY KEY,
    Fornavn NVARCHAR(50) NOT NULL,
    Efternavn NVARCHAR(50) NOT NULL,
    Fødselsdato DATE NOT NULL CHECK (Fødselsdato <= GETDATE())
);

-- Elev. Samme opbygning som Underviser
CREATE TABLE Elev (
    ElevId INT IDENTITY(1,1) PRIMARY KEY,
    Fornavn NVARCHAR(50) NOT NULL,
    Efternavn NVARCHAR(50) NOT NULL,
    Fødselsdato DATE NOT NULL CHECK (Fødselsdato <= GETDATE())
);

-- Fag. Hvert fag hører til ét hovedforløb og har én underviser (1:mange begge veje)
CREATE TABLE Fag (
    FagId INT IDENTITY(1,1) PRIMARY KEY,
    Navn NVARCHAR(100) NOT NULL,
    HovedforløbId INT NOT NULL REFERENCES Hovedforløb(HovedforløbId),
    UnderviserId INT NOT NULL REFERENCES Underviser(UnderviserId),
    UNIQUE (Navn, HovedforløbId)   -- samme fagnavn kan ikke oprettes to gange i samme hovedforløb
);

-- Tilmelding: koblingstabel for mange:mange mellem Elev og Fag
CREATE TABLE Tilmelding (
    ElevId INT NOT NULL REFERENCES Elev(ElevId) ON DELETE CASCADE,  -- slettes eleven, slettes tilmeldingerne også
    FagId INT NOT NULL REFERENCES Fag(FagId),
    PRIMARY KEY (ElevId, FagId)     -- samme elev kan ikke tilmeldes samme fag to gange
);