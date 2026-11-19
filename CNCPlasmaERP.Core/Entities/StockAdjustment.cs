using System;
using CNCPlasmaERP.Core.Common;

namespace CNCPlasmaERP.Core.Entities
{
    /// <summary>Audited physical-count correction to a material's on-hand balance.</summary>
    public class StockAdjustment : BaseEntity
    {
        public int MaterialId { get; set; }
        public Material Material { get; set; } = null!;
        public DateTime AdjustmentDate { get; set; } = DateTime.Today;
        public decimal PreviousStockKg { get; set; }
        public decimal NewStockKg { get; set; }
        public int? PreviousSheetCount { get; set; }
        public int? NewSheetCount { get; set; }
        public string Reason { get; set; } = string.Empty;
        public int? CreatedByUserId { get; set; }
        public User? CreatedByUser { get; set; }
    }
}
