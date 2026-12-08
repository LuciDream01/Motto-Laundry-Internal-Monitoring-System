using System;
using System.Globalization;
using System.Net.Mail;
using System.Windows;
using System.Windows.Controls;
using MottoLaundry.Models;
using MottoLaundry.Services;

namespace MottoLaundry.Views.CustomerRecord
{
    public partial class UpdateOrderView : UserControl
    {
        // ==========================================
        // FIELDS
        // ==========================================

        private OrderModel? _originalOrder;

        private bool _hasUnsavedChanges;
        private bool _isLoading;
        private bool _isSaving;

        // ==========================================
        // EVENTS
        // ==========================================

        public event EventHandler? NavigateBackRequested;

        public event EventHandler<OrderUpdateEventArgs>?
            OrderUpdateRequested;

        // ==========================================
        // CONSTRUCTOR
        // ==========================================

        public UpdateOrderView()
        {
            InitializeComponent();

            InitializeDate();

            InitializeEvents();
        }

        // ==========================================
        // INITIALIZE DATE
        // ==========================================

        private void InitializeDate()
        {
            txtCurrentDate.Text =
                DateTime.Now.ToString("MMM dd, yyyy");
        }

        // ==========================================
        // INITIALIZE EVENTS
        // ==========================================

        private void InitializeEvents()
        {
            txtCustomerName.TextChanged +=
                OnInputChanged;

            txtCustomerEmail.TextChanged +=
                OnInputChanged;

            txtServiceCode.TextChanged +=
                OnInputChanged;

            txtLoadQuantity.TextChanged +=
                OnInputChanged;

            txtQuantityIn.TextChanged +=
                OnInputChanged;

            txtTurnaroundTime.TextChanged +=
                OnInputChanged;

            btnBack.Click += btnBack_Click;

            btnCancel.Click += btnCancel_Click;
        }

        // ==========================================
        // LOAD EXISTING ORDER
        // ==========================================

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

            _isLoading = true;

            try
            {
                _originalOrder = order;

                // ==================================
                // RETRIEVE EXISTING VALUES
                // ==================================

                txtTrackingNumber.Text =
                    order.TrackingNumber;

                txtCustomerName.Text =
                    order.CustomerName;

                txtCustomerEmail.Text =
                    order.CustomerEmail ?? string.Empty;

                txtServiceCode.Text =
                    order.ServiceCode;

                txtLoadQuantity.Text =
                    order.Load.ToString(
                        "0.##",
                        CultureInfo.CurrentCulture);

                txtQuantityIn.Text =
                    order.QuantityIn.ToString();

                txtTurnaroundTime.Text =
                    order.TurnaroundTime.ToString();

                // ==================================
                // UPDATE HEADER BADGES
                // ==================================

                txtOrderTrackingBadge.Text =
                    order.TrackingNumber;

                txtOrderStatusBadge.Text =
                    order.ServiceStatus;

                // ==================================
                // TRACKING NUMBER IS ALWAYS LOCKED
                // ==================================

                txtTrackingNumber.IsReadOnly = true;

                // ==================================
                // APPLY EDITING RESTRICTIONS
                // ==================================

                ApplyEditingRestrictions();

                // ==================================
                // RESET CHANGE TRACKING
                // ==================================

                _hasUnsavedChanges = false;
            }
            finally
            {
                _isLoading = false;
            }

            UpdateUnsavedChangesText();

            UpdateQuantityChangeText();
        }

        // ==========================================
        // CHECK IF PROCESSING HAS STARTED
        // ==========================================

        private bool HasProcessingStarted()
        {
            if (_originalOrder == null)
                return false;

            return

                !string.Equals(
                    _originalOrder.Washing.Status,
                    "Not Started",
                    StringComparison.OrdinalIgnoreCase)

                ||

                !string.Equals(
                    _originalOrder.Drying.Status,
                    "Not Started",
                    StringComparison.OrdinalIgnoreCase)

                ||

                !string.Equals(
                    _originalOrder.Folding.Status,
                    "Not Started",
                    StringComparison.OrdinalIgnoreCase)

                ||

                !string.Equals(
                    _originalOrder.Packing.Status,
                    "Not Started",
                    StringComparison.OrdinalIgnoreCase);
        }

        // ==========================================
        // APPLY EDITING RESTRICTIONS
        // ==========================================

        private void ApplyEditingRestrictions()
        {
            if (_originalOrder == null)
                return;

            bool isDispatched =
                _originalOrder.IsDispatched

                ||

                string.Equals(
                    _originalOrder.ServiceStatus,
                    "Dispatched",
                    StringComparison.OrdinalIgnoreCase);

            bool processingStarted =
                HasProcessingStarted();

            // Dispatched orders cannot be edited.

            txtCustomerName.IsReadOnly =
                isDispatched || _isSaving;

            txtCustomerEmail.IsReadOnly =
                isDispatched || _isSaving;

            txtServiceCode.IsReadOnly =
                isDispatched || _isSaving;

            txtLoadQuantity.IsReadOnly =
                isDispatched || _isSaving;

            txtTurnaroundTime.IsReadOnly =
                isDispatched || _isSaving;

            // Quantity In cannot be changed once
            // any processing stage has started.

            txtQuantityIn.IsReadOnly =
                isDispatched
                || processingStarted
                || _isSaving;

            if (isDispatched)
            {
                txtQuantityInHelper.Text =
                    "Locked. This order has already been dispatched.";
            }
            else if (processingStarted)
            {
                txtQuantityInHelper.Text =
                    "Locked. Laundry processing has already started.";
            }
            else
            {
                txtQuantityInHelper.Text =
                    "Enter the total number of items received.";
            }

            string nameError = CustomerNameService.GetValidationError(
                txtCustomerName.Text);

            txtCustomerNameWarning.Text = nameError;
            txtCustomerNameWarning.Visibility =
                string.IsNullOrEmpty(nameError) || isDispatched
                    ? Visibility.Collapsed
                    : Visibility.Visible;

            btnUpdate.IsEnabled =
                !isDispatched && !_isSaving &&
                string.IsNullOrEmpty(nameError);

            btnBack.IsEnabled = !_isSaving;

            btnCancel.IsEnabled = !_isSaving;
        }

        // ==========================================
        // INPUT CHANGE EVENT
        // ==========================================

        private void OnInputChanged(
            object sender,
            TextChangedEventArgs e)
        {
            if (_isLoading || _originalOrder == null)
                return;

            _hasUnsavedChanges = HasOrderChanges();

            if (ReferenceEquals(sender, txtCustomerName))
                ApplyEditingRestrictions();

            UpdateUnsavedChangesText();

            UpdateQuantityChangeText();
        }

        // ==========================================
        // DETECT UNSAVED CHANGES
        // ==========================================

        private bool HasOrderChanges()
        {
            if (_originalOrder == null)
                return false;

            string customerName =
                txtCustomerName.Text.Trim();

            string customerEmail =
                txtCustomerEmail.Text.Trim();

            string serviceCode =
                txtServiceCode.Text.Trim();

            bool nameChanged =
                !string.Equals(
                    customerName,
                    _originalOrder.CustomerName,
                    StringComparison.Ordinal);

            bool emailChanged =
                !string.Equals(
                    customerEmail,
                    _originalOrder.CustomerEmail ?? "",
                    StringComparison.Ordinal);

            bool serviceChanged =
                !string.Equals(
                    serviceCode,
                    _originalOrder.ServiceCode,
                    StringComparison.OrdinalIgnoreCase);

            // ======================================
            // CHECK LOAD QUANTITY
            // ======================================

            bool loadChanged = true;

            if (double.TryParse(
                txtLoadQuantity.Text.Trim(),
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out double currentLoad))
            {
                loadChanged =
                    Math.Abs(
                        currentLoad -
                        _originalOrder.Load) > 0.000001;
            }

            // ======================================
            // CHECK QUANTITY IN
            // ======================================

            bool quantityInChanged = true;

            if (int.TryParse(
                txtQuantityIn.Text.Trim(),
                out int currentQuantityIn))
            {
                quantityInChanged =
                    currentQuantityIn !=
                    _originalOrder.QuantityIn;
            }

            // ======================================
            // CHECK TURNAROUND TIME
            // ======================================

            bool turnaroundChanged = true;

            if (int.TryParse(
                txtTurnaroundTime.Text.Trim(),
                out int currentTurnaround))
            {
                turnaroundChanged =
                    currentTurnaround !=
                    _originalOrder.TurnaroundTime;
            }

            return nameChanged
                || emailChanged
                || serviceChanged
                || loadChanged
                || quantityInChanged
                || turnaroundChanged;
        }

        // ==========================================
        // UPDATE UNSAVED CHANGES INDICATOR
        // ==========================================

        private void UpdateUnsavedChangesText()
        {
            if (_isSaving)
            {
                txtUnsavedChanges.Text =
                    "Saving changes...";

                return;
            }

            txtUnsavedChanges.Text =
                _hasUnsavedChanges

                    ? "You have unsaved changes."

                    : "No unsaved changes.";
        }

        // ==========================================
        // DISPLAY LOAD QUANTITY DIFFERENCE
        // ==========================================

        private void UpdateQuantityChangeText()
        {
            if (_originalOrder == null)
            {
                txtQuantityChange.Text = "";
                return;
            }

            if (!double.TryParse(
                txtLoadQuantity.Text.Trim(),
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out double currentLoad)

                || double.IsNaN(currentLoad)

                || double.IsInfinity(currentLoad))
            {
                txtQuantityChange.Text =
                    "Enter a valid load quantity.";

                return;
            }

            double difference =
                currentLoad - _originalOrder.Load;

            if (Math.Abs(difference) < 0.000001)
            {
                txtQuantityChange.Text =
                    $"Original load: {_originalOrder.Load:0.##}";

                return;
            }

            string sign =
                difference > 0 ? "+" : "";

            txtQuantityChange.Text =
                $"Original load: {_originalOrder.Load:0.##}" +
                $" | Change: {sign}{difference:0.##}";
        }

        // ==========================================
        // VALIDATE USER INPUT
        // ==========================================

        private bool ValidateInputs(
            out OrderModel? updatedOrder)
        {
            updatedOrder = null;

            if (_originalOrder == null)
            {
                ShowValidationMessage(
                    "No order was selected.");

                return false;
            }

            // ======================================
            // CHECK DISPATCHED STATUS
            // ======================================

            if (_originalOrder.IsDispatched

                ||

                string.Equals(
                    _originalOrder.ServiceStatus,
                    "Dispatched",
                    StringComparison.OrdinalIgnoreCase))
            {
                ShowValidationMessage(
                    "Dispatched orders cannot be updated.");

                return false;
            }

            // ======================================
            // CUSTOMER NAME
            // ======================================

            string customerName =
                txtCustomerName.Text.Trim();

            if (string.IsNullOrWhiteSpace(customerName))
            {
                ShowValidationMessage(
                    "Customer name is required.");

                txtCustomerName.Focus();

                return false;
            }

            if (customerName.Length > 100)
            {
                ShowValidationMessage(
                    "Customer name cannot exceed 100 characters.");

                txtCustomerName.Focus();

                return false;
            }

            string nameError = CustomerNameService.GetValidationError(customerName);

            if (!string.IsNullOrEmpty(nameError))
            {
                ShowValidationMessage(nameError);
                txtCustomerName.Focus();
                return false;
            }

            // ======================================
            // CUSTOMER EMAIL (OPTIONAL)
            // ======================================

            string customerEmail =
                txtCustomerEmail.Text.Trim();

            if (!string.IsNullOrWhiteSpace(customerEmail))
            {
                if (customerEmail.Length > 254

                    ||

                    !MailAddress.TryCreate(
                        customerEmail,
                        out var emailAddress)

                    ||

                    !string.Equals(
                        emailAddress.Address,
                        customerEmail,
                        StringComparison.OrdinalIgnoreCase))
                {
                    ShowValidationMessage(
                        "Please enter a valid email address.");

                    txtCustomerEmail.Focus();

                    return false;
                }
            }

            // ======================================
            // SERVICE CODE
            // ======================================

            string serviceCode =
                txtServiceCode.Text
                    .Trim()
                    .ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(serviceCode))
            {
                ShowValidationMessage(
                    "Service code is required.");

                txtServiceCode.Focus();

                return false;
            }

            if (serviceCode.Length > 10)
            {
                ShowValidationMessage(
                    "Service code cannot exceed 10 characters.");

                txtServiceCode.Focus();

                return false;
            }

            // ======================================
            // LOAD QUANTITY
            // ======================================

            if (!double.TryParse(
                txtLoadQuantity.Text.Trim(),
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out double load)

                || double.IsNaN(load)

                || double.IsInfinity(load)

                || load <= 0

                || load > 99999999.99)
            {
                ShowValidationMessage(
                    "Please enter a valid load quantity greater than zero.");

                txtLoadQuantity.Focus();

                return false;
            }

            decimal decimalLoad =
                Convert.ToDecimal(load);

            if (decimal.Round(decimalLoad, 2) != decimalLoad)
            {
                ShowValidationMessage(
                    "Load quantity can only have up to two decimal places.");

                txtLoadQuantity.Focus();

                return false;
            }

            // ======================================
            // QUANTITY IN
            // ======================================

            if (!int.TryParse(
                txtQuantityIn.Text.Trim(),
                out int quantityIn)

                || quantityIn <= 0)
            {
                ShowValidationMessage(
                    "Quantity In must be a positive whole number.");

                txtQuantityIn.Focus();

                return false;
            }

            // Prevent changes once processing starts.

            if (HasProcessingStarted()

                && quantityIn != _originalOrder.QuantityIn)
            {
                ShowValidationMessage(
                    "Quantity In cannot be changed after " +
                    "laundry processing has started.");

                return false;
            }

            // ======================================
            // TURNAROUND TIME
            // ======================================

            if (!int.TryParse(
                txtTurnaroundTime.Text.Trim(),
                out int turnaroundTime)

                || turnaroundTime <= 0)
            {
                ShowValidationMessage(
                    "Turnaround Time must be a positive " +
                    "whole number of hours.");

                txtTurnaroundTime.Focus();

                return false;
            }

            // ======================================
            // CREATE UPDATED ORDER MODEL
            // ======================================

            updatedOrder = new OrderModel
            {
                TrackingNumber =
                    _originalOrder.TrackingNumber,

                CustomerName =
                    customerName,

                CustomerEmail =
                    customerEmail,

                ServiceCode =
                    serviceCode,

                Load =
                    load,

                QuantityIn =
                    quantityIn,

                TurnaroundTime =
                    turnaroundTime,

                // Preserve existing order information.

                CreatedAt =
                    _originalOrder.CreatedAt,

                ServiceStatus =
                    _originalOrder.ServiceStatus,

                ScheduleStatus =
                    _originalOrder.ScheduleStatus,

                ProgressStage =
                    _originalOrder.ProgressStage,

                IsDispatched =
                    _originalOrder.IsDispatched,

                QuantityOut =
                    _originalOrder.QuantityOut,

                StorageID =
                    _originalOrder.StorageID,

                StorageCode =
                    _originalOrder.StorageCode,

                Notes =
                    _originalOrder.Notes,

                PhotoPath =
                    _originalOrder.PhotoPath
            };

            return true;
        }

        // ==========================================
        // VALIDATION MESSAGE
        // ==========================================

        private void ShowValidationMessage(
            string message)
        {
            MessageBox.Show(
                message,
                "Validation",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        // ==========================================
        // UPDATE BUTTON
        // ==========================================

        private void btnUpdate_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isSaving)
                return;

            if (!ValidateInputs(out OrderModel? updatedOrder)

                || updatedOrder == null)
            {
                return;
            }

            // ======================================
            // CHECK IF THERE ARE CHANGES
            // ======================================

            if (!HasOrderChanges())
            {
                MessageBox.Show(
                    "No changes were made to this order.",
                    "Update Order",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            // ======================================
            // CONFIRM UPDATE
            // ======================================

            MessageBoxResult result =
                MessageBox.Show(
                    $"Are you sure you want to update " +
                    $"order {updatedOrder.TrackingNumber}?",
                    "Confirm Update",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            // ======================================
            // CHECK EVENT SUBSCRIBER
            // ======================================

            if (OrderUpdateRequested == null)
            {
                MessageBox.Show(
                    "The update operation is not connected.",
                    "Update Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                return;
            }

            // ======================================
            // PASS UPDATED ORDER TO MAIN WINDOW
            // ======================================

            SetSaving(true);

            try
            {
                OrderUpdateRequested.Invoke(
                    this,
                    new OrderUpdateEventArgs(updatedOrder));
            }
            catch (Exception ex)
            {
                SetSaving(false);

                MessageBox.Show(
                    $"Unable to update order:\n{ex.Message}",
                    "Update Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ==========================================
        // CONTROL SAVING STATE
        // ==========================================

        public void SetSaving(bool isSaving)
        {
            _isSaving = isSaving;

            btnUpdate.Content =
                isSaving
                    ? "Updating..."
                    : "Update order";

            ApplyEditingRestrictions();

            UpdateUnsavedChangesText();
        }

        // ==========================================
        // MARK SUCCESSFUL UPDATE
        // ==========================================

        public void MarkAsSaved()
        {
            _hasUnsavedChanges = false;

            UpdateUnsavedChangesText();
        }

        // ==========================================
        // BACK BUTTON
        // ==========================================

        private void btnBack_Click(
            object sender,
            RoutedEventArgs e)
        {
            RequestNavigationBack();
        }

        // ==========================================
        // CANCEL BUTTON
        // ==========================================

        private void btnCancel_Click(
            object sender,
            RoutedEventArgs e)
        {
            RequestNavigationBack();
        }

        // ==========================================
        // HANDLE NAVIGATION
        // ==========================================

        private void RequestNavigationBack()
        {
            if (_isSaving)
                return;

            if (_hasUnsavedChanges)
            {
                MessageBoxResult result =
                    MessageBox.Show(
                        "You have unsaved changes.\n\n" +
                        "Are you sure you want to leave " +
                        "without saving?",
                        "Unsaved Changes",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes)
                    return;
            }

            NavigateBackRequested?.Invoke(
                this,
                EventArgs.Empty);
        }
    }

    // ==============================================
    // ORDER UPDATE EVENT ARGUMENTS
    // ==============================================

    public class OrderUpdateEventArgs : EventArgs
    {
        public OrderModel Order { get; }

        public OrderUpdateEventArgs(OrderModel order)
        {
            Order = order
                ?? throw new ArgumentNullException(
                    nameof(order));
        }
    }
}