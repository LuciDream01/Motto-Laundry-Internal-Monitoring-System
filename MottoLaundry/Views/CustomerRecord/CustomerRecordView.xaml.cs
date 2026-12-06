
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using MottoLaundry.Models;
using MottoLaundry.ViewModel;

namespace MottoLaundry.Views.CustomerRecord
{
    public partial class CustomerRecordView : UserControl
    {
        // ==========================================
        // FIELDS
        // ==========================================

        private readonly CustomerRecordViewModel _viewModel;

        private readonly CollectionViewSource _customerRecordsSource;

        private readonly ICollectionView _customerRecordsView;

        private bool _isDeleting;

        // ==========================================
        // NAVIGATION EVENTS
        // ==========================================

        public event EventHandler? NavigateToAddOrderRequested;

        public event EventHandler<OrderModel>? NavigateToUpdateOrderRequested;

        // ==========================================
        // CONSTRUCTOR
        // ==========================================

        public CustomerRecordView(CustomerRecordViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;

            txtCurrentDate.Text =
                DateTime.Now.ToString("MMMM dd, yyyy");

            // ======================================
            // INITIALIZE CUSTOMER RECORD FILTERING
            // ======================================

            _customerRecordsSource =
                new CollectionViewSource
                {
                    Source = _viewModel.Orders
                };

            _customerRecordsView =
                _customerRecordsSource.View;

            _customerRecordsView.Filter =
                FilterCustomerRecords;

            dgCustomerRecords.ItemsSource =
                _customerRecordsView;

            txtSearchCustomer.TextChanged +=
                txtSearchCustomer_TextChanged;

            DeleteConfirmation.DeleteConfirmed +=
                DeleteConfirmation_DeleteConfirmed;

            DeleteConfirmation.Cancelled += (s, e) =>
            {
                DeleteOverlayHost.Visibility =
                    Visibility.Collapsed;
            };
        }

        // ==========================================
        // SEARCH CUSTOMER RECORDS
        // ==========================================

        private void txtSearchCustomer_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            _customerRecordsView.Refresh();

            dgCustomerRecords.SelectedItem = null;
        }

        // ==========================================
        // CUSTOMER RECORD FILTER
        // ==========================================

        private bool FilterCustomerRecords(object item)
        {
            if (item is not OrderModel order)
                return false;

            string searchText =
                txtSearchCustomer.Text.Trim();

            // Display all orders when search is empty.

            if (string.IsNullOrWhiteSpace(searchText))
                return true;

            // Search by tracking number, customer name,
            // or service code.

            return MatchesSearch(
                       order.TrackingNumber,
                       searchText)

                   || MatchesSearch(
                       order.CustomerName,
                       searchText)

                   || MatchesSearch(
                       order.ServiceCode,
                       searchText);
        }

        // ==========================================
        // CASE-INSENSITIVE SEARCH COMPARISON
        // ==========================================

        private static bool MatchesSearch(
            string? value,
            string searchText)
        {
            return !string.IsNullOrWhiteSpace(value) &&

                   value.IndexOf(
                       searchText,
                       StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // ==========================================
        // ADD NEW ORDER
        // ==========================================

        private void btnAddNewOrder_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigateToAddOrderRequested?.Invoke(
                this,
                EventArgs.Empty);
        }

        // ==========================================
        // UPDATE EXISTING ORDER
        // ==========================================

        private void UpdateOrder_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.DataContext is OrderModel order)
            {
                // Select the order associated
                // with the clicked Update button.

                dgCustomerRecords.SelectedItem = order;

                // Navigate to the existing
                // UpdateOrderView UserControl.

                NavigateToUpdateOrderRequested?.Invoke(
                    this,
                    order);
            }
        }

        // ==========================================
        // DELETE EXISTING ORDER
        // ==========================================

        private void DeleteOrder_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isDeleting ||
                sender is not Button button ||
                button.DataContext is not OrderModel order)
            {
                return;
            }

            // Select the order associated
            // with the clicked Delete button.

            dgCustomerRecords.SelectedItem = order;

            // Display delete confirmation overlay.

            DeleteOverlayHost.Visibility =
                Visibility.Visible;

            // Pass selected order information.

            DeleteConfirmation.Show(
                order.TrackingNumber,
                order.CustomerName,
                order.CustomerEmail ?? string.Empty,
                order.ServiceCode,
                order.Load,
                order.QuantityIn,
                order.TurnaroundTime);
        }

        // ==========================================
        // DELETE CONFIRMATION
        // ==========================================

        private async void DeleteConfirmation_DeleteConfirmed(
            object? sender,
            DeleteOrderEventArgs e)
        {
            if (_isDeleting)
                return;

            _isDeleting = true;

            try
            {
                // Delete selected order through ViewModel.

                await _viewModel.DeleteOrderAsync(
                    e.TrackingNumber);

                // Hide confirmation overlay.

                DeleteOverlayHost.Visibility =
                    Visibility.Collapsed;

                // Display success message.

                MessageBox.Show(
                    "Order permanently deleted.",
                    "Delete Order",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DeleteOverlayHost.Visibility =
                    Visibility.Collapsed;

                MessageBox.Show(
                    $"Unable to delete order:\n{ex.Message}",
                    "Delete Order",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                _isDeleting = false;
            }
        }
    }
}
