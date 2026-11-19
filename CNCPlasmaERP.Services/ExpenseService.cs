using System.Collections.Generic;
using System.Linq;
using System;
using System.Data;
using System.Threading.Tasks;
using CNCPlasmaERP.Core.Entities;
using CNCPlasmaERP.Core.Authorization;
using CNCPlasmaERP.Core.Exceptions;
using CNCPlasmaERP.Core.Enums;
using CNCPlasmaERP.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace CNCPlasmaERP.Services
{
    public class ExpenseService : IExpenseService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ExpenseService> _logger;
        private readonly ICurrentUserContext _currentUserContext;

        public ExpenseService(IUnitOfWork unitOfWork, ICurrentUserContext currentUserContext, ILogger<ExpenseService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _currentUserContext = currentUserContext;
        }

        public async Task<IReadOnlyList<Expense>> GetAllAsync()
        {
            ServiceAuthorization.Require(_currentUserContext, Permission.ManageExpenses);
            var expenses = await _unitOfWork.Expenses.GetAllAsync();
            return expenses.OrderByDescending(e => e.ExpenseDate).ToList();
        }

        public async Task<IReadOnlyList<Expense>> GetByCategoryAsync(ExpenseCategory category)
        {
            ServiceAuthorization.Require(_currentUserContext, Permission.ManageExpenses);
            var expenses = await _unitOfWork.Expenses.FindAsync(e => e.Category == category);
            return expenses.OrderByDescending(e => e.ExpenseDate).ToList();
        }

        public async Task<IReadOnlyList<Expense>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate, ExpenseCategory? category = null)
        {
            ServiceAuthorization.Require(_currentUserContext, Permission.ManageExpenses);
            if (toDate.Date < fromDate.Date)
                throw new BusinessValidationException("The end date cannot be earlier than the start date.");

            var query = _unitOfWork.Expenses.Query()
                .Where(e => e.ExpenseDate >= fromDate.Date && e.ExpenseDate < toDate.Date.AddDays(1));
            if (category.HasValue) query = query.Where(e => e.Category == category.Value);
            return await query.OrderByDescending(e => e.ExpenseDate).ThenByDescending(e => e.Id).ToListAsync();
        }

        public async Task<IReadOnlyList<ExpenseCorrection>> GetCorrectionHistoryAsync(int expenseId)
        {
            ServiceAuthorization.Require(_currentUserContext, Permission.ManageExpenses);
            return await _unitOfWork.ExpenseCorrections.Query()
                .Include(c => c.ChangedByUser)
                .Where(c => c.ExpenseId == expenseId)
                .OrderByDescending(c => c.ChangedAt).ThenByDescending(c => c.Id)
                .ToListAsync();
        }

        public async Task<Expense> CreateAsync(Expense expense)
        {
            ServiceAuthorization.Require(_currentUserContext, Permission.ManageExpenses);
            expense.Amount = Math.Round(expense.Amount, 2, MidpointRounding.AwayFromZero);
            ValidateExpense(expense);
            await _unitOfWork.Expenses.AddAsync(expense);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "Expense recorded: {Category} — {Amount} to '{PaidTo}'", expense.Category, expense.Amount, expense.PaidTo);

            return expense;
        }

        public async Task UpdateAsync(Expense expense, string reason, int? changedByUserId)
        {
            ServiceAuthorization.Require(_currentUserContext, Permission.ManageExpenses);
            expense.Amount = Math.Round(expense.Amount, 2, MidpointRounding.AwayFromZero);
            ValidateExpense(expense);
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5 || reason.Trim().Length > 500)
                throw new BusinessValidationException("Enter a correction reason between 5 and 500 characters.");

            _unitOfWork.DetachAllTrackedEntities();
            await using var transaction = await _unitOfWork.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                var current = await _unitOfWork.Expenses.GetByIdAsync(expense.Id)
                    ?? throw new KeyNotFoundException($"Expense {expense.Id} not found.");

                if (current.ExpenseDate == expense.ExpenseDate && current.Category == expense.Category &&
                    current.Amount == expense.Amount && current.PaidTo == expense.PaidTo &&
                    current.Description == expense.Description && current.Method == expense.Method &&
                    current.ReferenceNumber == expense.ReferenceNumber)
                    throw new BusinessValidationException("There are no expense changes to save.");

                await _unitOfWork.ExpenseCorrections.AddAsync(new ExpenseCorrection
                {
                    Expense = current,
                    ChangedAt = DateTime.Now,
                    PreviousExpenseDate = current.ExpenseDate,
                    NewExpenseDate = expense.ExpenseDate,
                    PreviousCategory = current.Category,
                    NewCategory = expense.Category,
                    PreviousAmount = current.Amount,
                    NewAmount = expense.Amount,
                    PreviousPaidTo = current.PaidTo,
                    NewPaidTo = expense.PaidTo,
                    PreviousDescription = current.Description,
                    NewDescription = expense.Description,
                    PreviousMethod = current.Method,
                    NewMethod = expense.Method,
                    PreviousReferenceNumber = current.ReferenceNumber,
                    NewReferenceNumber = expense.ReferenceNumber,
                    Reason = reason.Trim(),
                    ChangedByUserId = changedByUserId
                });

                current.ExpenseDate = expense.ExpenseDate;
                current.Category = expense.Category;
                current.Amount = expense.Amount;
                current.PaidTo = expense.PaidTo;
                current.Description = expense.Description;
                current.Method = expense.Method;
                current.ReferenceNumber = expense.ReferenceNumber;

                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                _logger.LogInformation("Expense {ExpenseId} corrected by {UserId}: {Reason}", current.Id, changedByUserId, reason.Trim());
            }
            catch
            {
                await transaction.RollbackAsync();
                _unitOfWork.DetachAllTrackedEntities();
                throw;
            }
        }

        private static void ValidateExpense(Expense expense)
        {
            if (expense.Amount <= 0)
                throw new BusinessValidationException("Expense amount must be greater than zero.");
            if (!Enum.IsDefined(expense.Category) || !Enum.IsDefined(expense.Method))
                throw new BusinessValidationException("Select a valid expense category and payment method.");
            if (expense.PaidTo?.Length > 150 || expense.ReferenceNumber?.Length > 60)
                throw new BusinessValidationException("Paid To is limited to 150 characters and Reference Number to 60.");
        }
    }
}
