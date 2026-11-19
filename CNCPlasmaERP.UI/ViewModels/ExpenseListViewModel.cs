using System;
using System.Collections.ObjectModel;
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
    public partial class ExpenseListViewModel : ViewModelBase
    {
        private readonly IExpenseService _expenseService;
        private readonly ICurrentUserContext _currentUserContext;

        public ExpenseListViewModel(IExpenseService expenseService, ICurrentUserContext currentUserContext, ILogger<ExpenseListViewModel> logger)
            : base(logger)
        {
            _expenseService = expenseService;
            _currentUserContext = currentUserContext;
            FromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            ToDate = DateTime.Today;
            ExpenseDate = DateTime.Today;
            _ = LoadAsync();
        }

        public ObservableCollection<Expense> Expenses { get; } = new();
        public ObservableCollection<ExpenseCorrection> CorrectionHistory { get; } = new();

        public ExpenseCategory[] Categories => new[]
        {
            ExpenseCategory.Maintenance, ExpenseCategory.Electricity, ExpenseCategory.Rent,
            ExpenseCategory.Consumables, ExpenseCategory.Fuel, ExpenseCategory.Other
        };

        public Array PaymentMethods => Enum.GetValues(typeof(PaymentMethod));

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsEditing))]
        [NotifyPropertyChangedFor(nameof(FormTitle))]
        [NotifyPropertyChangedFor(nameof(FormButtonText))]
        private Expense? selectedExpense;

        public bool IsEditing => SelectedExpense is not null;
        public string FormTitle => IsEditing ? "Correct Expense" : "Add Expense";
        public string FormButtonText => IsEditing ? "Save Correction" : "Add Expense";

        [ObservableProperty] private DateTime fromDate;
        [ObservableProperty] private DateTime toDate;
        [ObservableProperty] private DateTime expenseDate;
        [ObservableProperty] private ExpenseCategory newCategory = ExpenseCategory.Maintenance;
        [ObservableProperty] private decimal newAmount;
        [ObservableProperty] private string? newPaidTo;
        [ObservableProperty] private string? newDescription;
        [ObservableProperty] private PaymentMethod newMethod = PaymentMethod.Cash;
        [ObservableProperty] private string? newReferenceNumber;
        [ObservableProperty] private string correctionReason = string.Empty;

        [RelayCommand]
        private async Task LoadAsync() => await RunBusyAsync(LoadDataAsync);

        private async Task LoadDataAsync()
        {
            var all = await _expenseService.GetByDateRangeAsync(FromDate, ToDate);
            Expenses.Clear();
            foreach (var expense in all.Where(e => e.Category != ExpenseCategory.Wages))
                Expenses.Add(expense);
        }

        [RelayCommand]
        private async Task SaveExpenseAsync()
        {
            await RunBusyAsync(async () =>
            {
                if (NewAmount <= 0)
                {
                    ErrorMessage = "Amount must be greater than zero.";
                    return;
                }

                var expense = new Expense
                {
                    Id = SelectedExpense?.Id ?? 0,
                    ExpenseDate = ExpenseDate.Date,
                    Category = NewCategory,
                    Amount = NewAmount,
                    PaidTo = Clean(NewPaidTo),
                    Description = Clean(NewDescription),
                    Method = NewMethod,
                    ReferenceNumber = Clean(NewReferenceNumber),
                    CreatedByUserId = SelectedExpense?.CreatedByUserId ?? _currentUserContext.CurrentUser?.Id
                };

                if (SelectedExpense is null)
                {
                    await _expenseService.CreateAsync(expense);
                    StatusMessage = "Expense recorded.";
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(CorrectionReason))
                    {
                        ErrorMessage = "Enter a reason for correcting this expense.";
                        return;
                    }
                    await _expenseService.UpdateAsync(expense, CorrectionReason, _currentUserContext.CurrentUser?.Id);
                    StatusMessage = "Expense correction saved and recorded in history.";
                }

                ResetForm();
                await LoadDataAsync();
            });
        }

        [RelayCommand]
        private async Task EditExpenseAsync(Expense expense)
        {
            await RunBusyAsync(async () =>
            {
                SelectedExpense = expense;
                ExpenseDate = expense.ExpenseDate.Date;
                NewCategory = expense.Category;
                NewAmount = expense.Amount;
                NewPaidTo = expense.PaidTo;
                NewDescription = expense.Description;
                NewMethod = expense.Method;
                NewReferenceNumber = expense.ReferenceNumber;
                CorrectionReason = string.Empty;
                await LoadCorrectionHistoryDataAsync(expense.Id);
            });
        }

        [RelayCommand]
        private void CancelEdit() => ResetForm();

        private void ResetForm()
        {
            SelectedExpense = null;
            ExpenseDate = DateTime.Today;
            NewCategory = ExpenseCategory.Maintenance;
            NewAmount = 0;
            NewPaidTo = null;
            NewDescription = null;
            NewMethod = PaymentMethod.Cash;
            NewReferenceNumber = null;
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
