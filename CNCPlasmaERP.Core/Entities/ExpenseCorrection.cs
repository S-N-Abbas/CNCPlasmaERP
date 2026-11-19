using System;
using CNCPlasmaERP.Core.Common;
using CNCPlasmaERP.Core.Enums;

namespace CNCPlasmaERP.Core.Entities
{
    /// <summary>Immutable before/after audit record for a corrected expense or wage.</summary>
    public class ExpenseCorrection : BaseEntity
    {
        public int ExpenseId { get; set; }
        public Expense Expense { get; set; } = null!;
        public DateTime ChangedAt { get; set; } = DateTime.Now;
        public DateTime PreviousExpenseDate { get; set; }
        public DateTime NewExpenseDate { get; set; }
        public ExpenseCategory PreviousCategory { get; set; }
        public ExpenseCategory NewCategory { get; set; }
        public decimal PreviousAmount { get; set; }
        public decimal NewAmount { get; set; }
        public string? PreviousPaidTo { get; set; }
        public string? NewPaidTo { get; set; }
        public string? PreviousDescription { get; set; }
        public string? NewDescription { get; set; }
        public PaymentMethod PreviousMethod { get; set; }
        public PaymentMethod NewMethod { get; set; }
        public string? PreviousReferenceNumber { get; set; }
        public string? NewReferenceNumber { get; set; }
        public string Reason { get; set; } = string.Empty;
        public int? ChangedByUserId { get; set; }
        public User? ChangedByUser { get; set; }
    }
}
