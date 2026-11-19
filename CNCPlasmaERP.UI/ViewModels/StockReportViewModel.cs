using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CNCPlasmaERP.Core.Entities;
using CNCPlasmaERP.Core.Interfaces;
using CNCPlasmaERP.Core.Reports;
using CNCPlasmaERP.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace CNCPlasmaERP.UI.ViewModels
{
    public partial class StockReportViewModel : ViewModelBase
    {
        private readonly IReportService _reportService;
        private readonly ISettingsService _settingsService;

        public StockReportViewModel(IReportService reportService, ISettingsService settingsService, ILogger<StockReportViewModel> logger)
            : base(logger)
        {
            _reportService = reportService;
            _settingsService = settingsService;

            fromDate = DateTime.Today.AddMonths(-1);
            toDate = DateTime.Today;
        }

        public ObservableCollection<StockMovementLine> Materials { get; } = new();

        [ObservableProperty]
        private DateTime? fromDate;

        [ObservableProperty]
        private DateTime? toDate;

        [ObservableProperty]
        private AppSettings? companySettings;

        [RelayCommand]
        private async Task LoadAsync() => await RunBusyAsync(LoadDataAsync);

        private async Task LoadDataAsync()
        {
            var from = FromDate ?? DateTime.Today.AddMonths(-1);
            var to = ToDate ?? DateTime.Today;
            if (from.Date > to.Date)
                throw new InvalidOperationException("The start date must be on or before the end date.");

            var materials = await _reportService.GetStockMovementReportAsync(from, to);
            Materials.Clear();
            foreach (var material in materials)
            {
                Materials.Add(material);
            }

            CompanySettings ??= await _settingsService.GetSettingsAsync();
        }
    }
}
