using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CNCPlasmaERP.Core.Entities;
using CNCPlasmaERP.Core.Authorization;
using CNCPlasmaERP.Core.Enums;
using CNCPlasmaERP.Core.Interfaces;
using CNCPlasmaERP.Core.Reports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CNCPlasmaERP.Services
{
    public class ReportService : IReportService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ReportService> _logger;
        private readonly ICurrentUserContext _currentUserContext;

        public ReportService(IUnitOfWork unitOfWork, ICurrentUserContext currentUserContext, ILogger<ReportService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _currentUserContext = currentUserContext;
        }

        public async Task<ProfitByMaterialReport> GetProfitByMaterialAsync(DateTime fromDate, DateTime toDate)
        {
            ServiceAuthorization.Require(_currentUserContext, Permission.ViewFinancialReports);
            var inclusiveToDate = toDate.Date.AddDays(1).AddTicks(-1);

            // Materialize first (ToListAsync), then group/aggregate in memory —
            // required because SellingAmount/CostAmount/ProfitAmount are
            // [NotMapped] computed properties that EF Core cannot translate into
            // SQL; they only exist once the entities are loaded into .NET objects.
            var usages = await _unitOfWork.JobMaterialUsages.Query()
                .Include(u => u.Material)
                .Include(u => u.Job)
                    .ThenInclude(j => j.Invoice)
                .Where(u => u.Job.Invoice != null
                         && u.Job.Invoice.InvoiceDate >= fromDate.Date
                         && u.Job.Invoice.InvoiceDate <= inclusiveToDate)
                .ToListAsync();
            var lines = usages
                .GroupBy(u => new { u.MaterialId, u.Material.Name, u.Material.Gauge })
                .Select(g => new ProfitByMaterialLine
                {
                    MaterialId = g.Key.MaterialId,
                    MaterialName = g.Key.Name,
                    Gauge = g.Key.Gauge,
                    TotalWeightKg = g.Sum(u => u.WeightUsedKg),
                    TotalRevenue = g.Sum(u => u.SellingAmount),
                    TotalCost = g.Sum(u => u.CostAmount)
                })
                .OrderByDescending(l => l.TotalProfit)
                .ToList();

            _logger.LogInformation(
                "Profit-by-material report generated for {FromDate:d} to {ToDate:d}: {LineCount} materials",
                fromDate, toDate, lines.Count);

            return new ProfitByMaterialReport
            {
                FromDate = fromDate,
                ToDate = toDate,
                Lines = lines
            };
        }

        public async Task<ProfitLossSummary> GetProfitLossSummaryAsync(DateTime fromDate, DateTime toDate)
        {
            ServiceAuthorization.Require(_currentUserContext, Permission.ViewFinancialReports);
            var inclusiveToDate = toDate.Date.AddDays(1).AddTicks(-1);

            var invoices = await _unitOfWork.Invoices.Query()
                .Include(i => i.Items)
                .Where(i => i.InvoiceDate >= fromDate.Date && i.InvoiceDate <= inclusiveToDate)
                .ToListAsync();

            var allItems = invoices.SelectMany(i => i.Items).ToList();
            var materialRevenue = allItems.Where(it => it.ItemType == InvoiceItemType.Material).Sum(it => it.Amount);
            var serviceRevenue = allItems.Where(it => it.ItemType == InvoiceItemType.Service).Sum(it => it.Amount);
            var carriageRevenue = allItems.Where(it => it.ItemType == InvoiceItemType.Carriage).Sum(it => it.Amount);

            var jobIds = invoices.Select(i => i.JobId).ToList();
            var materialCost = (await _unitOfWork.JobMaterialUsages.Query()
                    .Where(u => jobIds.Contains(u.JobId))
                    .ToListAsync())
                .Sum(u => u.CostAmount);

            var scrapSales = await _unitOfWork.ScrapSales.FindAsync(
                s => s.SaleDate >= fromDate.Date && s.SaleDate <= inclusiveToDate);
            var scrapIncome = scrapSales.Sum(s => s.TotalAmount);

            var expenses = await _unitOfWork.Expenses.FindAsync(
                e => e.ExpenseDate >= fromDate.Date && e.ExpenseDate <= inclusiveToDate);
            var stockPurchases = await _unitOfWork.StockPurchases.FindAsync(
                p => p.PurchaseDate >= fromDate.Date && p.PurchaseDate <= inclusiveToDate);
            var totalExpenses = expenses.Sum(e => e.Amount) + stockPurchases.Sum(p => p.CarriageCost);

            return new ProfitLossSummary
            {
                FromDate = fromDate,
                ToDate = toDate,
                MaterialRevenue = materialRevenue,
                ServiceRevenue = serviceRevenue,
                CarriageRevenue = carriageRevenue,
                OtherChargesRevenue = invoices.Sum(i => i.OtherCharges),
                InvoiceDiscounts = invoices.Sum(i => i.DiscountAmount),
                ScrapIncome = scrapIncome,
                MaterialCost = materialCost,
                TotalExpenses = totalExpenses
            };
        }

        public async Task<IReadOnlyList<Material>> GetStockReportAsync()
        {
            ServiceAuthorization.Require(_currentUserContext, Permission.ManageStock);
            var materials = await _unitOfWork.Materials.FindAsync(m => m.IsActive);
            return materials.OrderBy(m => m.Name).ToList();
        }

        public async Task<IReadOnlyList<StockMovementLine>> GetStockMovementReportAsync(DateTime fromDate, DateTime toDate)
        {
            ServiceAuthorization.Require(_currentUserContext, Permission.ManageStock);
            var from = fromDate.Date;
            var until = toDate.Date.AddDays(1);
            if (from > toDate.Date)
                throw new ArgumentException("The start date must be on or before the end date.", nameof(fromDate));

            var materials = await _unitOfWork.Materials.Query()
                .Where(m => m.IsActive)
                .OrderBy(m => m.Name)
                .ToListAsync();
            var ids = materials.Select(m => m.Id).ToList();

            // Use transaction dates consistently: purchases use PurchaseDate and consumption uses
            // the audit timestamp (CreatedAt). Current balances let us reconstruct the balance at
            // the end of the selected period, including stock on hand before recorded transactions.
            var purchases = await _unitOfWork.StockPurchases.Query()
                .Where(p => ids.Contains(p.MaterialId))
                .Select(p => new { p.MaterialId, p.PurchaseDate, p.WeightKg, p.SheetCount })
                .ToListAsync();
            var usages = await _unitOfWork.JobMaterialUsages.Query()
                .Where(u => ids.Contains(u.MaterialId))
                .Select(u => new { u.MaterialId, u.CreatedAt, u.WeightUsedKg, u.SheetsUsed })
                .ToListAsync();
            var adjustments = await _unitOfWork.StockAdjustments.Query()
                .Where(a => ids.Contains(a.MaterialId))
                .Select(a => new { a.MaterialId, a.AdjustmentDate, a.PreviousStockKg, a.NewStockKg, a.PreviousSheetCount, a.NewSheetCount })
                .ToListAsync();

            return materials.Select(material =>
            {
                var materialPurchases = purchases.Where(p => p.MaterialId == material.Id).ToList();
                var materialUsages = usages.Where(u => u.MaterialId == material.Id).ToList();
                var materialAdjustments = adjustments.Where(a => a.MaterialId == material.Id).ToList();
                var purchased = materialPurchases.Where(p => p.PurchaseDate >= from && p.PurchaseDate < until).ToList();
                var used = materialUsages.Where(u => u.CreatedAt >= from && u.CreatedAt < until).ToList();
                var purchasesAfter = materialPurchases.Where(p => p.PurchaseDate >= until).ToList();
                var usagesAfter = materialUsages.Where(u => u.CreatedAt >= until).ToList();
                var adjustmentPeriod = materialAdjustments.Where(a => a.AdjustmentDate >= from && a.AdjustmentDate < until).ToList();
                var adjustmentsAfter = materialAdjustments.Where(a => a.AdjustmentDate >= until).ToList();
                var adjustmentKg = adjustmentPeriod.Sum(a => a.NewStockKg - a.PreviousStockKg);
                var adjustmentSheets = adjustmentPeriod.Sum(a => (a.NewSheetCount ?? 0) - (a.PreviousSheetCount ?? 0));

                var closingKg = material.CurrentStockKg
                    - purchasesAfter.Sum(p => p.WeightKg)
                    + usagesAfter.Sum(u => u.WeightUsedKg)
                    - adjustmentsAfter.Sum(a => a.NewStockKg - a.PreviousStockKg);
                var purchasedSheets = SumNullableCounts(purchased.Select(p => p.SheetCount));
                var usedSheets = SumNullableCounts(used.Select(u => u.SheetsUsed));
                int? closingSheets = material.CurrentStockCount;
                if (closingSheets.HasValue)
                {
                    closingSheets = closingSheets.Value
                        - purchasesAfter.Sum(p => p.SheetCount ?? 0)
                        + usagesAfter.Sum(u => u.SheetsUsed ?? 0)
                        - adjustmentsAfter.Sum(a => (a.NewSheetCount ?? 0) - (a.PreviousSheetCount ?? 0));
                }

                return new StockMovementLine
                {
                    MaterialId = material.Id,
                    MaterialName = material.Name,
                    Type = material.Type.ToString(),
                    Gauge = material.Gauge,
                    PurchasedKg = purchased.Sum(p => p.WeightKg),
                    UsedKg = used.Sum(u => u.WeightUsedKg),
                    AdjustmentKg = adjustmentKg,
                    ClosingKg = closingKg,
                    OpeningKg = closingKg - purchased.Sum(p => p.WeightKg) + used.Sum(u => u.WeightUsedKg) - adjustmentKg,
                    PurchasedSheets = purchasedSheets,
                    UsedSheets = usedSheets,
                    ClosingSheets = closingSheets,
                    OpeningSheets = closingSheets.HasValue
                        ? closingSheets.Value - purchasedSheets.GetValueOrDefault() + usedSheets.GetValueOrDefault() - adjustmentSheets
                        : null,
                    ReorderLevelKg = material.ReorderLevelKg
                };
            }).ToList();
        }

        private static int? SumNullableCounts(IEnumerable<int?> values)
        {
            var counts = values.ToList();
            return counts.Any(v => v.HasValue) ? counts.Sum(v => v ?? 0) : null;
        }
    }
}
