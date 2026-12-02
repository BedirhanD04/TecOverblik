using System;
using System.Collections.Generic;
using System.Text;

namespace TecOverblik
{
    // DTO for en Hovedforløb-række i databasen.
    // Positional record: immutable, og mapper Dapper-kolonnenavne (HovedforløbId, Navn) til constructor-parametre
    internal sealed record HovedforløbInfo(int HovedforløbId, string Navn);
}
