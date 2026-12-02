using System;
using System.Collections.Generic;
using System.Text;

namespace TecOverblik
{
    // Alle data for et hovedforløb hentet fra databasen (fag, undervisere, elever)
    internal sealed record HovedforløbData(
    List<Fag> FagListe,
    List<Underviser> UnderviserListe,
    List<Elev> ElevListe);

}
