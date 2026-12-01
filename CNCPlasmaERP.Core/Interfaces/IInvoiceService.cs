using System.Threading.Tasks;
using CNCPlasmaERP.Core.Entities;

namespace CNCPlasmaERP.Core.Interfaces
{
    /// <summary>
    /// Builds a printable invoice from a completed Job: itemizes each material
    /// used plus service/carriage charges, applies tax per current AppSettings,
    /// marks the Job as Invoiced, and posts the debit to the customer's ledger —
    /// all as a single atomic operation.
    /// </summary>
    public interface IInvoiceService
    {
        Task<Invoice> CreateInvoiceFromJobAsync(int jobId, int? createdByUserId, decimal otherCharges = 0m, decimal discountAmount = 0m);

        /// <summary>Invoice with Customer, Job, Items and Payments loaded — for printing/detail screens.</summary>
        Task<Invoice?> GetInvoiceWithDetailsAsync(int invoiceId);

        Task<IReadOnlyList<Invoice>> GetAllInvoicesAsync();

        /// <summary>Unpaid/partially-paid invoices for one customer — for the Payments screen's invoice picker.</summary>
        Task<IReadOnlyList<Invoice>> GetOutstandingInvoicesForCustomerAsync(int customerId);

        Task AdjustInvoiceAsync(int invoiceId, decimal serviceCharges, decimal carriageCharges, decimal otherCharges,
            decimal discountAmount, decimal paidAmount, string reason, int? adjustedByUserId);
    }
}
