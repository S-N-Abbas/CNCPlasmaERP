using System;
using System.Linq;
using System.Threading.Tasks;
using CNCPlasmaERP.Core.Entities;
using CNCPlasmaERP.Core.Enums;
using CNCPlasmaERP.Core.Interfaces;
using CNCPlasmaERP.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace CNCPlasmaERP.UI.ViewModels
{
    public partial class InvoiceEditViewModel : ViewModelBase
    {
        private readonly IInvoiceService _invoiceService;
        private readonly ICurrentUserContext _currentUserContext;

        public InvoiceEditViewModel(IInvoiceService invoiceService, ICurrentUserContext currentUserContext, ILogger<InvoiceEditViewModel> logger)
            : base(logger)
        {
            _invoiceService = invoiceService;
            _currentUserContext = currentUserContext;
        }

        [ObservableProperty] private Invoice? invoice;
        [ObservableProperty] private decimal serviceCharges;
        [ObservableProperty] private decimal carriageCharges;
        [ObservableProperty] private decimal otherCharges;
        [ObservableProperty] private decimal discountAmount;
        [ObservableProperty] private decimal paidAmount;
        [ObservableProperty] private string correctionReason = string.Empty;

        public decimal MaterialCharges => Invoice?.Items.Where(i => i.ItemType == InvoiceItemType.Material).Sum(i => i.Amount) ?? 0m;
        public decimal PreviewSubtotal => MaterialCharges + ServiceCharges + CarriageCharges;
        public decimal PreviewTax => Invoice?.TaxApplied == true
            ? Math.Round((PreviewSubtotal + OtherCharges - DiscountAmount) * Invoice!.TaxPercentage / 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;
        public decimal PreviewTotal => PreviewSubtotal + OtherCharges - DiscountAmount + PreviewTax;
        public decimal PreviewBalance => PreviewTotal - PaidAmount;

        public event Action<bool?>? RequestClose;

        partial void OnInvoiceChanged(Invoice? value)
        {
            OnPropertyChanged(nameof(MaterialCharges));
            RefreshTotals();
        }

        partial void OnServiceChargesChanged(decimal value) => RefreshTotals();
        partial void OnCarriageChargesChanged(decimal value) => RefreshTotals();
        partial void OnOtherChargesChanged(decimal value) => RefreshTotals();
        partial void OnDiscountAmountChanged(decimal value) => RefreshTotals();
        partial void OnPaidAmountChanged(decimal value) => OnPropertyChanged(nameof(PreviewBalance));

        private void RefreshTotals()
        {
            OnPropertyChanged(nameof(PreviewSubtotal));
            OnPropertyChanged(nameof(PreviewTax));
            OnPropertyChanged(nameof(PreviewTotal));
            OnPropertyChanged(nameof(PreviewBalance));
        }

        public async Task LoadAsync(int invoiceId)
        {
            await RunBusyAsync(async () =>
            {
                Invoice = await _invoiceService.GetInvoiceWithDetailsAsync(invoiceId);
                if (Invoice is null)
                    throw new InvalidOperationException("The selected invoice could not be loaded.");
                ServiceCharges = Invoice.Items.Where(i => i.ItemType == InvoiceItemType.Service).Sum(i => i.Amount);
                CarriageCharges = Invoice.Items.Where(i => i.ItemType == InvoiceItemType.Carriage).Sum(i => i.Amount);
                OtherCharges = Invoice.OtherCharges;
                DiscountAmount = Invoice.DiscountAmount;
                PaidAmount = Invoice.PaidAmount;
                CorrectionReason = string.Empty;
            });
        }

        [RelayCommand]
        private async Task SaveAsync()
        {
            if (Invoice is null) return;
            var invoiceId = Invoice.Id;
            await RunBusyAsync(async () =>
            {
                await _invoiceService.AdjustInvoiceAsync(invoiceId, ServiceCharges, CarriageCharges, OtherCharges,
                    DiscountAmount, PaidAmount, CorrectionReason, _currentUserContext.CurrentUser?.Id);
                StatusMessage = "Invoice changes saved with an audit record.";
                RequestClose?.Invoke(true);
            });
        }

        [RelayCommand]
        private void Cancel() => RequestClose?.Invoke(false);
    }
}
