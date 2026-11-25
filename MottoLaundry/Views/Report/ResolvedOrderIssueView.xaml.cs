using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using MottoLaundry.Models;

namespace MottoLaundry.Views.Report
{
    public partial class ResolvedOrderIssueView : UserControl
    {
        // =====================================================
        // SECTION 1: NAVIGATION EVENT
        // =====================================================

        public event Action? OrderIssuesRequested;

        // =====================================================
        // SECTION 2: CONSTRUCTOR
        // =====================================================

        public ResolvedOrderIssueView()
        {
            InitializeComponent();
        }

        // =====================================================
        // SECTION 3: LOAD RESOLVED ORDERS
        // =====================================================

        public void LoadOrders(
            IEnumerable<OrderModel> orders)
        {
            // Directly connect the resolved order
            // collection from ReportViewModel.

            ResolvedDataGrid.ItemsSource = orders;
        }

        // =====================================================
        // SECTION 4: RETURN TO ORDER ISSUES
        // =====================================================

        private void OrderIssues_Click(
            object sender,
            RoutedEventArgs e)
        {
            OrderIssuesRequested?.Invoke();
        }
    }
}