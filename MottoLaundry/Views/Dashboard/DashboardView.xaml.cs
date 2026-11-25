using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using MottoLaundry.Models;
using MottoLaundry.ViewModel;

namespace MottoLaundry.Views.Dashboard
{
    public partial class DashboardView : UserControl
    {
        private readonly CustomerRecordViewModel _viewModel;

        private readonly ICollectionView _ordersView;

        private readonly ICollectionView _orderIssuesView;

        private string _selectedStatus = "All";

        public DashboardView(CustomerRecordViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel ??
                throw new ArgumentNullException(nameof(viewModel));

            txtCurrentDate.Text =
                DateTime.Now.ToString("MMMM dd, yyyy");

            // =========================================
            // MAIN ORDER DATAGRID
            // =========================================

            _ordersView =
                new ListCollectionView(_viewModel.Orders);

            _ordersView.Filter = FilterOrder;

            dgOrders.ItemsSource = _ordersView;

            // =========================================
            // ORDER ISSUES DATAGRID
            // =========================================

            _orderIssuesView =
                new ListCollectionView(_viewModel.Orders);

            _orderIssuesView.Filter = FilterOrderIssues;

            dgOrderIssues.ItemsSource = _orderIssuesView;

            // =========================================
            // REMOVE AUTOMATIC INITIAL SELECTION
            // =========================================

            ClearDataGridSelections();

            Loaded += DashboardView_Loaded;

            // =========================================
            // COLLECTION AND PROPERTY EVENTS
            // =========================================

            _viewModel.Orders.CollectionChanged +=
                Orders_CollectionChanged;

            foreach (OrderModel order in _viewModel.Orders)
            {
                order.PropertyChanged += Order_PropertyChanged;
            }

            UpdateDashboardCounts();

            UpdateSelectedCardAppearance();
        }

        // =============================================
        // DASHBOARD LOADED
        // =============================================

        private void DashboardView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            ClearDataGridSelections();
        }

        // =============================================
        // CLEAR DATAGRID SELECTIONS
        // =============================================

        private void ClearDataGridSelections()
        {
            dgOrders.UnselectAll();

            dgOrders.SelectedIndex = -1;

            dgOrderIssues.UnselectAll();

            dgOrderIssues.SelectedIndex = -1;
        }

        // =============================================
        // FILTER MAIN ORDER DATAGRID
        // =============================================

        private bool FilterOrder(object item)
        {
            if (item is not OrderModel order)
                return false;

            bool matchesStatus =
                _selectedStatus == "All" ||
                string.Equals(
                    order.ServiceStatus?.Trim(),
                    _selectedStatus,
                    StringComparison.OrdinalIgnoreCase);

            string search =
                txtSearch?.Text?.Trim() ?? "";

            bool matchesSearch =
                string.IsNullOrWhiteSpace(search) ||
                (order.TrackingNumber ?? "").Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase) ||
                (order.CustomerName ?? "").Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase);

            return matchesStatus && matchesSearch;
        }

        // =============================================
        // FILTER ORDER ISSUES DATAGRID
        // =============================================

        private bool FilterOrderIssues(object item)
        {
            if (item is not OrderModel order)
                return false;

            bool hasIssue = string.Equals(
                order.IssueStatus?.Trim(),
                "Issue",
                StringComparison.OrdinalIgnoreCase);

            bool hasNotes =
                !string.IsNullOrWhiteSpace(order.Notes);

            return hasIssue && hasNotes;
        }

        // =============================================
        // STATUS CARD CLICK
        // =============================================

        private void StatusCard_Click(
            object sender,
            MouseButtonEventArgs e)
        {
            if (sender is not Border selectedCard)
                return;

            string status =
                selectedCard.Tag?.ToString() ?? "All";

            _selectedStatus =
                _selectedStatus == status && status != "All"
                    ? "All"
                    : status;

            _ordersView.Refresh();

            UpdateSelectedCardAppearance();
        }

        // =============================================
        // SEARCH
        // =============================================

        private void txtSearch_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            _ordersView?.Refresh();
        }

        // =============================================
        // SELECTED CARD APPEARANCE
        // =============================================

        private void UpdateSelectedCardAppearance()
        {
            Border[] cards =
            {
                cardIntake,
                cardNotStarted,
                cardInProgress,
                cardCompleted,
                cardUnclaimed,
                cardDispatched
            };

            foreach (Border card in cards)
            {
                string status =
                    card.Tag?.ToString() ?? "All";

                bool isSelected =
                    status == _selectedStatus;

                card.BorderBrush = isSelected
                    ? new SolidColorBrush(
                        Color.FromRgb(8, 6, 94))
                    : Brushes.Transparent;

                card.BorderThickness = isSelected
                    ? new Thickness(2)
                    : new Thickness(0);
            }
        }

        // =============================================
        // ORDER COLLECTION CHANGES
        // =============================================

        private void Orders_CollectionChanged(
            object sender,
            NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null)
            {
                foreach (OrderModel order in e.OldItems)
                {
                    order.PropertyChanged -=
                        Order_PropertyChanged;
                }
            }

            if (e.NewItems != null)
            {
                foreach (OrderModel order in e.NewItems)
                {
                    order.PropertyChanged -=
                        Order_PropertyChanged;

                    order.PropertyChanged +=
                        Order_PropertyChanged;
                }
            }

            if (e.Action ==
                NotifyCollectionChangedAction.Reset)
            {
                foreach (OrderModel order in _viewModel.Orders)
                {
                    order.PropertyChanged -=
                        Order_PropertyChanged;

                    order.PropertyChanged +=
                        Order_PropertyChanged;
                }
            }

            UpdateDashboardCounts();

            _ordersView.Refresh();

            _orderIssuesView.Refresh();
        }

        // =============================================
        // ORDER PROPERTY CHANGES
        // =============================================

        private void Order_PropertyChanged(
            object sender,
            PropertyChangedEventArgs e)
        {
            // Refresh everything when all properties change.

            if (string.IsNullOrEmpty(e.PropertyName))
            {
                UpdateDashboardCounts();

                _ordersView.Refresh();

                _orderIssuesView.Refresh();

                return;
            }

            // Refresh main DataGrid and status counts.

            if (e.PropertyName ==
                nameof(OrderModel.ServiceStatus))
            {
                UpdateDashboardCounts();

                _ordersView.Refresh();
            }

            // Refresh main DataGrid when customer name
            // or tracking number changes.

            else if (
                e.PropertyName ==
                    nameof(OrderModel.CustomerName) ||
                e.PropertyName ==
                    nameof(OrderModel.TrackingNumber))
            {
                _ordersView.Refresh();
            }

            // Refresh Order Issues when issue-related
            // properties change.

            if (
                e.PropertyName ==
                    nameof(OrderModel.IssueStatus) ||
                e.PropertyName ==
                    nameof(OrderModel.Notes) ||
                e.PropertyName ==
                    nameof(OrderModel.TrackingNumber))
            {
                _orderIssuesView.Refresh();
            }
        }

        // =============================================
        // DASHBOARD COUNTS
        // =============================================

        private void UpdateDashboardCounts()
        {
            var orders = _viewModel.Orders;

            txtIntakeCount.Text =
                orders.Count.ToString();

            txtNotStartedCount.Text = orders.Count(x =>
                string.Equals(
                    x.ServiceStatus?.Trim(),
                    "Queued",
                    StringComparison.OrdinalIgnoreCase))
                .ToString();

            txtInProgressCount.Text = orders.Count(x =>
                string.Equals(
                    x.ServiceStatus?.Trim(),
                    "In Progress",
                    StringComparison.OrdinalIgnoreCase))
                .ToString();

            txtCompletedCount.Text = orders.Count(x =>
                string.Equals(
                    x.ServiceStatus?.Trim(),
                    "Completed",
                    StringComparison.OrdinalIgnoreCase))
                .ToString();

            txtUnclaimedCount.Text = orders.Count(x =>
                string.Equals(
                    x.ServiceStatus?.Trim(),
                    "In Storage",
                    StringComparison.OrdinalIgnoreCase))
                .ToString();

            txtDispatchedCount.Text = orders.Count(x =>
                string.Equals(
                    x.ServiceStatus?.Trim(),
                    "Dispatched",
                    StringComparison.OrdinalIgnoreCase))
                .ToString();
        }
    }
}