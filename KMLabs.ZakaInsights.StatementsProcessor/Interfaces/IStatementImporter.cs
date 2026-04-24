using System;
using System.Collections.Generic;
using System.Text;

namespace KMLabs.ZakaInsights.StatementsImporter.Interfaces
{
    public interface IStatementImporter
    {
        Task ImportAsync(Stream stream, CancellationToken ct = default);
    }
}
