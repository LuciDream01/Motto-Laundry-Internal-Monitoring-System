using System;
using System.Windows;
using System.Windows.Controls;

namespace MottoLaundry.Views.CustomerRecord
{
    /// <summary>
    /// Delete confirmation pop-up.
    /// Place it on top of the page and call Show().
    /// </summary>
    public partial class DeleteOrderView : UserControl
    {
        // ==========================================
        // EVENTS
        // ==========================================

        public event EventHandler<DeleteOrderEventArgs> DeleteConfirmed;

        public event EventHandler Cancelled;

        // ==========================================
        // CONSTRUCTOR
        // ==========================================

        public DeleteOrderView()
        {
            InitializeComponent();

            Visibility = Visibility.Collapsed;
        }

        // ==========================================
        // SHOW DELETE CONFIRMATION
        // ==========================================

        public void Show(
            string trackingNumber,
            string customerName,
            string customerEmail,
            string serviceCode,
            double loadQuantity,
            int quantityIn,
            int turnaroundTime,
            DateTime intakeDateTime)
        {
            // Tracking Number
            txtTrackingNumber.Text = trackingNumber;

            // Customer Name
            txtCustomerName.Text = customerName;

            // Customer Email (Optional)
            txtCustomerEmail.Text =
                string.IsNullOrWhiteSpace(customerEmail)
                    ? "Not provided"
                    : customerEmail;

            // Service Code
            txtServiceCode.Text = serviceCode;

            // Load Quantity
            txtLoadQuantity.Text =
                loadQuantity.ToString("0.##");

            // Quantity In
            txtQuantityIn.Text =
                quantityIn.ToString();

            // Turnaround Time
            txtTurnaroundTime.Text =
                $"{turnaroundTime} hours";

            // Intake Date and Time
            txtIntakeDateTime.Text =
                intakeDateTime.ToString(
                    "MMM dd, yyyy - hh:mm tt");

            // Display confirmation pop-up
            Visibility = Visibility.Visible;

            // Safe default focus
            btnCancel.Focus();
        }

        // ==========================================
        // HIDE DELETE CONFIRMATION
        // ==========================================

        public void Hide()
        {
            Visibility = Visibility.Collapsed;
        }

        // ==========================================
        // CANCEL DELETE
        // ==========================================

        private void btnCancel_Click(
            object sender,
            RoutedEventArgs e)
        {
            Hide();

            Cancelled?.Invoke(this, EventArgs.Empty);
        }

        // ==========================================
        // CONFIRM DELETE
        // ==========================================

        private void btnDelete_Click(
            object sender,
            RoutedEventArgs e)
        {
            var args = new DeleteOrderEventArgs
            {
                TrackingNumber = txtTrackingNumber.Text,

                CustomerName = txtCustomerName.Text
            };

            Hide();

            DeleteConfirmed?.Invoke(this, args);
        }
    }

    // ==============================================
    // DELETE ORDER EVENT ARGUMENTS
    // ==============================================

    public class DeleteOrderEventArgs : EventArgs
    {
        public string TrackingNumber { get; set; }

        public string CustomerName { get; set; }
    }
}