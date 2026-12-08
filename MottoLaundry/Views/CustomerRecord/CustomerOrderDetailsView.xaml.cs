using System;
using System.Globalization;
using System.Windows.Controls;
using MottoLaundry.Models;

namespace MottoLaundry.Views.CustomerRecord
{
    public partial class CustomerOrderDetailsView : UserControl
    {
        public event EventHandler? NavigateBackRequested;

        public CustomerOrderDetailsView(OrderModel order)
        {
            ArgumentNullException.ThrowIfNull(order);
            InitializeComponent();

            txtCurrentDate.Text = DateTime.Now.ToString("MMM dd, yyyy");
            txtOrderTrackingBadge.Text = order.TrackingNumber;
            txtOrderStatusBadge.Text = order.ServiceStatus;
            txtTrackingNumber.Text = order.TrackingNumber;
            txtCustomerName.Text = order.CustomerName;
            txtCustomerEmail.Text = order.CustomerEmail ?? string.Empty;
            txtServiceCode.Text = order.ServiceCode;
            txtTurnaroundTime.Text = order.TurnaroundTime.ToString();
            txtLoadQuantity.Text = order.Load.ToString("0.##", CultureInfo.CurrentCulture);
            txtQuantityIn.Text = order.QuantityIn.ToString();

            btnBack.Click += (sender, args) =>
                NavigateBackRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
