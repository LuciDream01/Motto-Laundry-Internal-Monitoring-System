using System;
using System.Windows;
using System.Windows.Controls;
using MottoLaundry.ViewModel;

namespace MottoLaundry.Views.CustomerRecord
{
    public partial class AddOrderView : UserControl
    {
        public event EventHandler? NavigateBackRequested;

        public AddOrderView(CustomerRecordViewModel viewModel)
        {
            InitializeComponent();

            // Set the DataContext so all your textboxes and SaveCommand work automatically
            DataContext = viewModel;

            txtCurrentDate.Text = System.DateTime.Now.ToString("MMMM dd, yyyy");

            Loaded += AddOrderView_Loaded;

            btnBack.Click += btnBack_Click;
        }

        private async void AddOrderView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            if (DataContext is CustomerRecordViewModel viewModel)
            {
                await viewModel.LoadServicesAsync();
            }
        }

        // ==========================================
        // BACK BUTTON
        // ==========================================

        private void btnBack_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigateBackRequested?.Invoke(
                this,
                EventArgs.Empty);
        }
    }
}