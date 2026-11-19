using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CNCPlasmaERP.Core.Entities;
using CNCPlasmaERP.Core.Interfaces;
using CNCPlasmaERP.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace CNCPlasmaERP.UI.ViewModels
{
    public partial class StockAdjustmentViewModel : ViewModelBase
    {
        private readonly IStockService _stockService;
        private readonly IMaterialService _materialService;
        private readonly ICurrentUserContext _currentUserContext;

        public StockAdjustmentViewModel(IStockService stockService, IMaterialService materialService, ICurrentUserContext currentUserContext, ILogger<StockAdjustmentViewModel> logger)
            : base(logger)
        {
            _stockService = stockService;
            _materialService = materialService;
            _currentUserContext = currentUserContext;
            AdjustmentDate = DateTime.Today;
            _ = LoadAsync();
        }

        public ObservableCollection<Material> Materials { get; } = new();
        public ObservableCollection<StockAdjustment> Adjustments { get; } = new();

        [ObservableProperty] private Material? selectedMaterial;
        [ObservableProperty] private DateTime adjustmentDate;
        [ObservableProperty] private decimal newStockKg;
        [ObservableProperty] private int? newSheetCount;
        [ObservableProperty] private string reason = string.Empty;

        partial void OnSelectedMaterialChanged(Material? value)
        {
            if (value is null) return;
            NewStockKg = value.CurrentStockKg;
            NewSheetCount = value.CurrentStockCount;
        }

        [RelayCommand]
        private async Task LoadAsync() => await RunBusyAsync(LoadDataAsync);

        private async Task LoadDataAsync()
        {
            var materials = await _materialService.GetActiveAsync();
            Materials.Clear();
            foreach (var material in materials) Materials.Add(material);
            if (SelectedMaterial is not null)
                SelectedMaterial = Materials.FirstOrDefault(m => m.Id == SelectedMaterial.Id);

            var history = await _stockService.GetRecentAdjustmentsAsync();
            Adjustments.Clear();
            foreach (var adjustment in history) Adjustments.Add(adjustment);
        }

        [RelayCommand]
        private async Task RecordAsync()
        {
            await RunBusyAsync(async () =>
            {
                if (SelectedMaterial is null)
                {
                    ErrorMessage = "Select a material.";
                    return;
                }
                if (NewStockKg < 0 || NewSheetCount < 0 || string.IsNullOrWhiteSpace(Reason))
                {
                    ErrorMessage = "Enter a non-negative physical count and a reason.";
                    return;
                }

                await _stockService.RecordAdjustmentAsync(new StockAdjustment
                {
                    MaterialId = SelectedMaterial.Id,
                    AdjustmentDate = AdjustmentDate.Date,
                    NewStockKg = NewStockKg,
                    NewSheetCount = NewSheetCount,
                    Reason = Reason.Trim(),
                    CreatedByUserId = _currentUserContext.CurrentUser?.Id
                });
                StatusMessage = "Physical stock count saved with an audit record.";
                NewStockKg = 0;
                NewSheetCount = null;
                Reason = string.Empty;
                await LoadDataAsync();
            });
        }
    }
}
