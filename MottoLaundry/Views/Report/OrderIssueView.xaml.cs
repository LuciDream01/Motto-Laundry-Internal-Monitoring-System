using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using MottoLaundry.Models;

namespace MottoLaundry.Views.Report
{
    public partial class OrderIssueView : UserControl
    {
        // =====================================================
        // SECTION 1: NAVIGATION EVENTS
        // =====================================================

        public event Action? ResolvedIssuesRequested;

        public event Action<OrderModel>? ResolveOrderRequested;

        // =====================================================
        // SECTION 2: CONSTRUCTOR
        // =====================================================

        public OrderIssueView()
        {
            InitializeComponent();
        }

        // =====================================================
        // SECTION 3: LOAD UNRESOLVED ORDERS
        // =====================================================

        public void LoadOrders(
            IEnumerable<OrderModel> orders)
        {
            // Directly connect the collection supplied
            // by ReportViewModel.

            IssueDataGrid.ItemsSource = orders;
        }

        // =====================================================
        // SECTION 4: NAVIGATE TO RESOLVED ORDER ISSUES
        // =====================================================

        private void ResolvedIssues_Click(
            object sender,
            RoutedEventArgs e)
        {
            ResolvedIssuesRequested?.Invoke();
        }

        // =====================================================
        // SECTION 5: SELECT ORDER ISSUE
        // =====================================================

        private void IssueDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (IssueDataGrid.SelectedItem
                is not OrderModel order)
            {
                return;
            }

            // Clear the current selection.

            IssueDataGrid.SelectedItem = null;

            // Prevent invalid order selection.

            if (order.IssueStatus != "Issue")
                return;

            // Request navigation to the resolution view.

            ResolveOrderRequested?.Invoke(order);
        }
    }
}