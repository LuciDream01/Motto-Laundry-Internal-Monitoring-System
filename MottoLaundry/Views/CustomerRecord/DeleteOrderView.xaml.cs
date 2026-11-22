using System;
using System.Windows;
using System.Windows.Controls;

namespace MottoLaundry.Views.CustomerRecord
{
    /// <summary>
    /// Delete confirmation pop-up. Place it on top of the page and call Show().
    /// </summary>
    public partial class DeleteOrderView : UserControl
    {
        /// <summary>Raised when the user presses "Delete order". The host performs the database delete.</summary>
        public event EventHandler<DeleteOrderEventArgs> DeleteConfirmed;

        /// <summary>Raised when the user cancels (Cancel, X, or Esc).</summary>
        public event EventHandler Cancelled;

        public DeleteOrderView()
        {
            InitializeComponent();
            Visibility = Visibility.Collapsed;
        }

        /// <summary>Show the pop-up for the given order.</summary>
        public void Show(string trackingNumber,
                         string customerName,
                         string serviceCode,
                         double loadQuantity)
        {
            txtTrackingNumber.Text = trackingNumber;
            txtCustomerName.Text = customerName;
            txtServiceCode.Text = serviceCode;
            txtLoadQuantity.Text = loadQuantity.ToString("0.##");

            Visibility = Visibility.Visible;
            btnCancel.Focus();   // safe default: Enter/Space will not delete by accident
        }

        public void Hide()
        {
            Visibility = Visibility.Collapsed;
        }

        // Used by Cancel, the X button and Esc (Cancel has IsCancel="True").
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            Hide();
            Cancelled?.Invoke(this, EventArgs.Empty);
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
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

    public class DeleteOrderEventArgs : EventArgs
    {
        public string TrackingNumber { get; set; }
        public string CustomerName { get; set; }
    }
}