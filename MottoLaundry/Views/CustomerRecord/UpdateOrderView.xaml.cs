
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using MottoLaundry.Models;

namespace MottoLaundry.Views.CustomerRecord
{
    /// <summary>
    /// Interaction logic for UpdateOrderView.xaml
    /// </summary>
    public partial class UpdateOrderView : UserControl
    {
        // The original order being edited
        private OrderModel? _originalOrder;

        // Indicates whether the user modified any fields
        private bool _hasUnsavedChanges;

        // Navigation event for returning to Customer Records
        public event EventHandler? NavigateBackRequested;

        // Event raised after an update is validated
        public event EventHandler<OrderUpdateEventArgs>? OrderUpdateRequested;

        public UpdateOrderView()
        {
            InitializeComponent();

            InitializeDate();
            InitializeEvents();
        }

        // ============================================
        // INITIALIZE CURRENT DATE
        // ============================================

        private void InitializeDate()
        {
            txtCurrentDate.Text =
                DateTime.Now.ToString("MMM dd, yyyy");
        }

        // ============================================
        // INITIALIZE TEXTBOX EVENTS
        // ============================================

        private void InitializeEvents()
        {
            txtCustomerName.TextChanged += Input_TextChanged;
            txtServiceCode.TextChanged += Input_TextChanged;
            txtLoadQuantity.TextChanged += Input_TextChanged;

            btnBack.Click += btnBack_Click;
            btnCancel.Click += btnCancel_Click;
        }

        // ============================================
        // LOAD SELECTED ORDER
        // ============================================

        public void LoadOrder(OrderModel order)
        {
            if (order == null)
            {
                MessageBox.Show(
                    "No order was selected.",
                    "Update Order",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            _originalOrder = order;

            // Populate the existing XAML controls
            txtTrackingNumber.Text = order.TrackingNumber;
            txtCustomerName.Text = order.CustomerName;
            txtServiceCode.Text = order.ServiceCode;

            txtLoadQuantity.Text =
                order.Load.ToString(CultureInfo.CurrentCulture);

            // Display order information
            txtOrderTrackingBadge.Text =
                order.TrackingNumber;

            txtOrderStatusBadge.Text =
                order.ServiceStatus;

            _hasUnsavedChanges = false;

            UpdateUnsavedChangesText();
            UpdateQuantityChangeText();
        }

        // ============================================
        // DETECT INPUT CHANGES
        // ============================================

        private void Input_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            if (_originalOrder == null)
            {
                return;
            }

            _hasUnsavedChanges = HasOrderChanges();

            UpdateUnsavedChangesText();
            UpdateQuantityChangeText();
        }

        // ============================================
        // CHECK WHETHER VALUES CHANGED
        // ============================================

        private bool HasOrderChanges()
        {
            if (_originalOrder == null)
            {
                return false;
            }

            bool customerChanged =
                txtCustomerName.Text.Trim() !=
                (_originalOrder.CustomerName ?? "").Trim();

            bool serviceChanged =
                txtServiceCode.Text.Trim() !=
                (_originalOrder.ServiceCode ?? "").Trim();

            bool loadChanged = true;

            if (double.TryParse(
                txtLoadQuantity.Text,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out double newLoad))
            {
                loadChanged =
                    newLoad != _originalOrder.Load;
            }

            return customerChanged ||
                   serviceChanged ||
                   loadChanged;
        }

        // ============================================
        // UPDATE UNSAVED CHANGES MESSAGE
        // ============================================

        private void UpdateUnsavedChangesText()
        {
            if (_originalOrder == null)
            {
                txtUnsavedChanges.Text = "";
                return;
            }

            txtUnsavedChanges.Text =
                _hasUnsavedChanges
                    ? "You have unsaved changes."
                    : "";
        }

        // ============================================
        // DISPLAY LOAD QUANTITY DIFFERENCE
        // ============================================

        private void UpdateQuantityChangeText()
        {
            if (_originalOrder == null)
            {
                txtQuantityChange.Text = "";
                return;
            }

            if (!double.TryParse(
                txtLoadQuantity.Text,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out double newLoad))
            {
                txtQuantityChange.Text = "";
                return;
            }

            double difference =
                newLoad - _originalOrder.Load;

            if (difference > 0)
            {
                txtQuantityChange.Text =
                    $"+{difference:0.##} from original load";
            }
            else if (difference < 0)
            {
                txtQuantityChange.Text =
                    $"{difference:0.##} from original load";
            }
            else
            {
                txtQuantityChange.Text = "";
            }
        }

        // ============================================
        // VALIDATE USER INPUT
        // ============================================

        private bool ValidateInputs(
            out double validLoad)
        {
            validLoad = 0;

            if (_originalOrder == null)
            {
                MessageBox.Show(
                    "Please select an order first.",
                    "Update Order",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            if (string.IsNullOrWhiteSpace(
                txtCustomerName.Text))
            {
                MessageBox.Show(
                    "Customer name is required.",
                    "Validation Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                txtCustomerName.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(
                txtServiceCode.Text))
            {
                MessageBox.Show(
                    "Service code is required.",
                    "Validation Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                txtServiceCode.Focus();
                return false;
            }

            if (!double.TryParse(
                txtLoadQuantity.Text,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out validLoad))
            {
                MessageBox.Show(
                    "Please enter a valid load quantity.",
                    "Validation Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                txtLoadQuantity.Focus();
                return false;
            }

            if (validLoad <= 0)
            {
                MessageBox.Show(
                    "Load quantity must be greater than zero.",
                    "Validation Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                txtLoadQuantity.Focus();
                return false;
            }

            return true;
        }

        // ============================================
        // UPDATE ORDER BUTTON
        // ============================================

        private void btnUpdate_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (!ValidateInputs(out double validLoad))
            {
                return;
            }

            if (!_hasUnsavedChanges)
            {
                MessageBox.Show(
                    "No changes were made to this order.",
                    "Update Order",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            MessageBoxResult confirmation =
                MessageBox.Show(
                    "Are you sure you want to update this order?",
                    "Confirm Update",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

            if (confirmation != MessageBoxResult.Yes)
            {
                return;
            }

            // Prepare the validated update.
            // The parent ViewModel/service will be responsible
            // for saving these values to SQL Server.

            var updateArgs = new OrderUpdateEventArgs(
                _originalOrder!.TrackingNumber,
                txtCustomerName.Text.Trim(),
                txtServiceCode.Text.Trim(),
                validLoad);

            if (OrderUpdateRequested == null)
            {
                MessageBox.Show(
                    "The update service is not connected yet. " +
                    "No changes have been saved.",
                    "Update Order",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            OrderUpdateRequested.Invoke(this, updateArgs);
        }

        // ============================================
        // BACK BUTTON
        // ============================================

        private void btnBack_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigateBack();
        }

        // ============================================
        // CANCEL BUTTON
        // ============================================

        private void btnCancel_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigateBack();
        }

        // ============================================
        // NAVIGATION WITH UNSAVED CHANGES CHECK
        // ============================================

        private void NavigateBack()
        {
            if (_hasUnsavedChanges)
            {
                MessageBoxResult result =
                    MessageBox.Show(
                        "You have unsaved changes. " +
                        "Are you sure you want to leave?",
                        "Unsaved Changes",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            NavigateBackRequested?.Invoke(
                this,
                EventArgs.Empty);
        }
    }

    // ============================================
    // ORDER UPDATE EVENT DATA
    // ============================================

    public class OrderUpdateEventArgs : EventArgs
    {
        public string TrackingNumber { get; }
        public string CustomerName { get; }
        public string ServiceCode { get; }
        public double Load { get; }

        public OrderUpdateEventArgs(
            string trackingNumber,
            string customerName,
            string serviceCode,
            double load)
        {
            TrackingNumber = trackingNumber;
            CustomerName = customerName;
            ServiceCode = serviceCode;
            Load = load;
        }
    }
}
