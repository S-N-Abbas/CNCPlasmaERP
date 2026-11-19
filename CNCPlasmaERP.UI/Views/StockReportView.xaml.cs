using System.Linq;
using System.Windows;
using System.Windows.Controls;
using CNCPlasmaERP.UI.Models;
using CNCPlasmaERP.UI.ViewModels;

namespace CNCPlasmaERP.UI.Views
{
    public partial class StockReportView : UserControl
    {
        public StockReportView()
        {
            InitializeComponent();
        }

        private void PrintButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not StockReportViewModel vm || vm.CompanySettings is null)
            {
                return;
            }

            var printDialog = new PrintDialog();
            if (printDialog.ShowDialog() != true)
            {
                return;
            }
            printDialog.PrintTicket.PageOrientation = System.Printing.PageOrientation.Landscape;

            var printData = new StockPrintData
            {
                Settings = vm.CompanySettings,
                Materials = vm.Materials.ToList(),
                FromDate = vm.FromDate ?? System.DateTime.Today.AddMonths(-1),
                ToDate = vm.ToDate ?? System.DateTime.Today
            };

            var printView = new StockReportPrintView
            {
                DataContext = printData
            };

            printView.Measure(new Size(printView.Width, printView.Height));
            printView.Arrange(new Rect(0, 0, printView.Width, printView.Height));
            printView.UpdateLayout();

            printDialog.PrintVisual(printView, "Stock Report");
        }
    }
}
