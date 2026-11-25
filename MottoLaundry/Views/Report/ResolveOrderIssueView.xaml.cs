using System;
using System.Windows;
using System.Windows.Controls;
using MottoLaundry.Models;

namespace MottoLaundry.Views.Report
{
    public partial class ResolveOrderIssueView : UserControl
    {
        // =====================================================
        // SECTION 1: SELECTED ORDER
        // =====================================================

        private OrderModel? _selectedOrder;

        // =====================================================
        // SECTION 2: NAVIGATION AND RESOLUTION EVENTS
        // =====================================================

        public event Action? BackRequested;

        public event Action<OrderModel>? ResolveRequested;

        // =====================================================
        // SECTION 3: DEFAULT CONSTRUCTOR
        // =====================================================

        public ResolveOrderIssueView()
        {
            InitializeComponent();

            // Disable resolution when no order is selected.

            ResolveButton.IsEnabled = false;
        }

        // =====================================================
        // SECTION 4: CONSTRUCTOR WITH SELECTED ORDER
        // =====================================================

        public ResolveOrderIssueView(OrderModel order)
            : this()
        {
            LoadOrder(order);
        }

        // =====================================================
        // SECTION 5: LOAD SELECTED ORDER
        // =====================================================

        public void LoadOrder(OrderModel order)
        {
            _selectedOrder = order ??
                throw new ArgumentNullException(nameof(order));

            // Bind the selected order to the XAML.
            // TrackingNumber and Notes will be displayed
            // automatically through data binding.

            DataContext = _selectedOrder;

            // Only unresolved orders can be resolved.

            ResolveButton.IsEnabled =
                _selectedOrder.IssueStatus == "Issue";
        }

        // =====================================================
        // SECTION 6: BACK BUTTON
        // =====================================================

        private void Back_Click(
            object sender,
            RoutedEventArgs e)
        {
            // Return without modifying the order.

            BackRequested?.Invoke();
        }

        // =====================================================
        // SECTION 7: RESOLVE BUTTON
        // =====================================================

        private void Resolve_Click(
            object sender,
            RoutedEventArgs e)
        {
            // Ensure that an order is selected.

            if (_selectedOrder == null)
                return;

            // Prevent already resolved orders
            // from being resolved again.

            if (_selectedOrder.IssueStatus != "Issue")
                return;

            // Request the resolution operation.
            // ReportView will handle this event.

            ResolveRequested?.Invoke(_selectedOrder);
        }
    }
}