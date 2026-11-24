using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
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

            dgCustomerRecords.ItemsSource =
                _viewModel.Orders;

            DeleteConfirmation.DeleteConfirmed +=
                DeleteConfirmation_DeleteConfirmed;

            DeleteConfirmation.Cancelled += (s, e) =>
            {
                DeleteOverlayHost.Visibility =
                    Visibility.Collapsed;
            };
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
        // RIGHT-CLICK ORDER SELECTION
        // ==========================================

        private void dgCustomerRecords_PreviewMouseRightButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            DependencyObject? current =
                e.OriginalSource as DependencyObject;

            while (current != null && current is not DataGridRow)
            {
                current = VisualTreeHelper.GetParent(current);
            }

            if (current is DataGridRow row &&
                row.Item is OrderModel)
            {
                dgCustomerRecords.SelectedItem = row.Item;

                row.IsSelected = true;
            }
            else
            {
                dgCustomerRecords.SelectedItem = null;
            }
        }

        // ==========================================
        // ORDER CONTEXT MENU
        // ==========================================

        private void OrderContextMenu_Opened(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is ContextMenu menu)
            {
                bool hasOrder =
                    dgCustomerRecords.SelectedItem is OrderModel;

                foreach (object item in menu.Items)
                {
                    if (item is MenuItem option)
                    {
                        option.IsEnabled = hasOrder;
                    }
                }
            }
        }

        // ==========================================
        // UPDATE EXISTING ORDER
        // ==========================================

        private void UpdateOrder_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (dgCustomerRecords.SelectedItem is OrderModel order)
            {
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
                dgCustomerRecords.SelectedItem is not OrderModel order)
            {
                return;
            }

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