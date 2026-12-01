using System.Windows;
using CNCPlasmaERP.UI.ViewModels;

namespace CNCPlasmaERP.UI.Views
{
    public partial class InvoiceEditWindow : Window
    {
        public InvoiceEditWindow(InvoiceEditViewModel viewModel, int invoiceId)
        {
            InitializeComponent();
            DataContext = viewModel;
            viewModel.RequestClose += result =>
            {
                DialogResult = result;
                Close();
            };
            Loaded += async (_, _) => await viewModel.LoadAsync(invoiceId);
        }
    }
}
