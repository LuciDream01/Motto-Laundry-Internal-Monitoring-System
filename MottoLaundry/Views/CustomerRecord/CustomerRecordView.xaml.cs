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
        private readonly CustomerRecordViewModel _viewModel;
        private bool _isDeleting;
        public event EventHandler? NavigateToAddOrderRequested;
        public event EventHandler<OrderModel>? NavigateToUpdateOrderRequested;

        public CustomerRecordView(CustomerRecordViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            txtCurrentDate.Text = DateTime.Now.ToString("MMMM dd, yyyy");
            dgCustomerRecords.ItemsSource = _viewModel.Orders;
            DeleteConfirmation.DeleteConfirmed += DeleteConfirmation_DeleteConfirmed;
            DeleteConfirmation.Cancelled += (s, e) => DeleteOverlayHost.Visibility = Visibility.Collapsed;
        }

        private void btnAddNewOrder_Click(object sender, RoutedEventArgs e)
        {
            NavigateToAddOrderRequested?.Invoke(this, EventArgs.Empty);
        }

        private void dgCustomerRecords_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            DependencyObject? current = e.OriginalSource as DependencyObject;
            while (current != null && current is not DataGridRow)
                current = VisualTreeHelper.GetParent(current);
            if (current is DataGridRow row && row.Item is OrderModel)
            {
                dgCustomerRecords.SelectedItem = row.Item;
                row.IsSelected = true;
            }
            else
            {
                dgCustomerRecords.SelectedItem = null;
            }
        }

        private void OrderContextMenu_Opened(object sender, RoutedEventArgs e)
        {
            if (sender is ContextMenu menu)
            {
                bool hasOrder = dgCustomerRecords.SelectedItem is OrderModel;
                foreach (object item in menu.Items)
                    if (item is MenuItem option) option.IsEnabled = hasOrder;
            }
        }

        private void UpdateOrder_Click(object sender, RoutedEventArgs e)
        {
            if (dgCustomerRecords.SelectedItem is OrderModel order)
                NavigateToUpdateOrderRequested?.Invoke(this, order);
        }

        private void DeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (_isDeleting || dgCustomerRecords.SelectedItem is not OrderModel order)
                return;
            DeleteOverlayHost.Visibility = Visibility.Visible;
            DeleteConfirmation.Show(order.TrackingNumber, order.CustomerName,
                order.ServiceCode, order.Load);
        }

        private async void DeleteConfirmation_DeleteConfirmed(object? sender, DeleteOrderEventArgs e)
        {
            if (_isDeleting) return;
            _isDeleting = true;
            try
            {
                await _viewModel.DeleteOrderAsync(e.TrackingNumber);
                DeleteOverlayHost.Visibility = Visibility.Collapsed;
                MessageBox.Show("Order permanently deleted.", "Delete Order",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DeleteOverlayHost.Visibility = Visibility.Collapsed;
                MessageBox.Show($"Unable to delete order:\n{ex.Message}", "Delete Order",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally { _isDeleting = false; }
        }
    }
}
