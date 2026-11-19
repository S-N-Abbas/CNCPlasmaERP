namespace CNCPlasmaERP.Core.Reports
{
    /// <summary>Stock movement totals and reconstructed balances for one material and date range.</summary>
    public class StockMovementLine
    {
        public int MaterialId { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Gauge { get; set; } = string.Empty;
        public decimal OpeningKg { get; set; }
        public decimal PurchasedKg { get; set; }
        public decimal UsedKg { get; set; }
        public decimal AdjustmentKg { get; set; }
        public decimal ClosingKg { get; set; }
        public int? OpeningSheets { get; set; }
        public int? PurchasedSheets { get; set; }
        public int? UsedSheets { get; set; }
        public int? ClosingSheets { get; set; }
        public decimal? ReorderLevelKg { get; set; }
    }
}
