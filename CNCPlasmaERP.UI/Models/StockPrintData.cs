using System;
using System.Collections.Generic;
using CNCPlasmaERP.Core.Entities;
using CNCPlasmaERP.Core.Reports;

namespace CNCPlasmaERP.UI.Models
{
    public class StockPrintData
    {
        public AppSettings Settings { get; init; } = null!;
        public IReadOnlyList<StockMovementLine> Materials { get; init; } = new List<StockMovementLine>();
        public DateTime FromDate { get; init; }
        public DateTime ToDate { get; init; }
        public DateTime PrintedOn { get; init; } = DateTime.Now;
    }
}
