using System;
using System.Collections.ObjectModel;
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
    public partial class WagesViewModel : ViewModelBase
    {
        private readonly IExpenseService _expenseService;
        private readonly ICurrentUserContext _currentUserContext;

        public WagesViewModel(IExpenseService expenseService, ICurrentUserContext currentUserContext, ILogger<WagesViewModel> logger)
            : base(logger)
        {
            _expenseService = expenseService;
            _currentUserContext = currentUserContext;
            FromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            ToDate = DateTime.Today;
            ExpenseDate = DateTime.Today;
            _ = LoadAsync();
        }

        public ObservableCollection<Expense> WagePayments { get; } = new();
        public ObservableCollection<ExpenseCorrection> CorrectionHistory { get; } = new();
        public Array PaymentMethods => Enum.GetValues(typeof(PaymentMethod));

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsEditing))]
        [NotifyPropertyChangedFor(nameof(FormTitle))]
        [NotifyPropertyChangedFor(nameof(FormButtonText))]
        private Expense? selectedWage;

        public bool IsEditing => SelectedWage is not null;
        public string FormTitle => IsEditing ? "Correct Wage Payment" : "Record Wage Payment";
        public string FormButtonText => IsEditing ? "Save Correction" : "Record Payment";

        [ObservableProperty] private DateTime fromDate;
        [ObservableProperty] private DateTime toDate;
        [ObservableProperty] private DateTime expenseDate;
        [ObservableProperty] private string workerName = string.Empty;
        [ObservableProperty] private decimal amount;
        [ObservableProperty] private PaymentMethod method = PaymentMethod.Cash;
        [ObservableProperty] private string? notes;
        [ObservableProperty] private string? referenceNumber;
        [ObservableProperty] private string correctionReason = string.Empty;

        [RelayCommand]
        private async Task LoadAsync() => await RunBusyAsync(LoadDataAsync);

        private async Task LoadDataAsync()
        {
            var wages = await _expenseService.GetByDateRangeAsync(FromDate, ToDate, ExpenseCategory.Wages);
            WagePayments.Clear();
            foreach (var wage in wages) WagePayments.Add(wage);
        }

        [RelayCommand]
        private async Task SaveWageAsync()
        {
            await RunBusyAsync(async () =>
            {
                if (string.IsNullOrWhiteSpace(WorkerName))
                {
                    ErrorMessage = "Enter the worker's name.";
                    return;
                }
                if (Amount <= 0)
                {
                    ErrorMessage = "Amount must be greater than zero.";
                    return;
                }

                var wage = new Expense
                {
                    Id = SelectedWage?.Id ?? 0,
                    ExpenseDate = ExpenseDate.Date,
                    Category = ExpenseCategory.Wages,
                    Amount = Amount,
                    PaidTo = WorkerName.Trim(),
                    Description = Clean(Notes),
                    Method = Method,
                    ReferenceNumber = Clean(ReferenceNumber),
                    CreatedByUserId = SelectedWage?.CreatedByUserId ?? _currentUserContext.CurrentUser?.Id
                };

                if (SelectedWage is null)
                {
                    await _expenseService.CreateAsync(wage);
                    StatusMessage = "Wage payment recorded.";
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(CorrectionReason))
                    {
                        ErrorMessage = "Enter a reason for correcting this wage payment.";
                        return;
                    }
                    await _expenseService.UpdateAsync(wage, CorrectionReason, _currentUserContext.CurrentUser?.Id);
                    StatusMessage = "Wage correction saved and recorded in history.";
                }

                ResetForm();
                await LoadDataAsync();
            });
        }

        [RelayCommand]
        private async Task EditWageAsync(Expense wage)
        {
            await RunBusyAsync(async () =>
            {
                SelectedWage = wage;
                ExpenseDate = wage.ExpenseDate.Date;
                WorkerName = wage.PaidTo ?? string.Empty;
                Amount = wage.Amount;
                Method = wage.Method;
                Notes = wage.Description;
                ReferenceNumber = wage.ReferenceNumber;
                CorrectionReason = string.Empty;
                await LoadCorrectionHistoryDataAsync(wage.Id);
            });
        }

        [RelayCommand]
        private void CancelEdit() => ResetForm();

        private void ResetForm()
        {
            SelectedWage = null;
            ExpenseDate = DateTime.Today;
            WorkerName = string.Empty;
            Amount = 0;
            Method = PaymentMethod.Cash;
            Notes = null;
            ReferenceNumber = null;
            CorrectionReason = string.Empty;
            CorrectionHistory.Clear();
        }

        private async Task LoadCorrectionHistoryDataAsync(int expenseId)
        {
            CorrectionHistory.Clear();
            foreach (var correction in await _expenseService.GetCorrectionHistoryAsync(expenseId))
                CorrectionHistory.Add(correction);
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
