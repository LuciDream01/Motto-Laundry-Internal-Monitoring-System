using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MottoLaundry.Models;
using MottoLaundry.Services;

namespace MottoLaundry.ViewModel
{
    public class ReportViewModel : INotifyPropertyChanged
    {
        // =====================================================
        // SECTION 1: SERVICE
        // =====================================================

        private readonly ReportService _reportService;

        // =====================================================
        // SECTION 2: ORDER COLLECTIONS
        // =====================================================

        private List<OrderModel> _allOrders =
            new List<OrderModel>();

        public ObservableCollection<OrderModel> OrderIssues
        {
            get;
        } = new ObservableCollection<OrderModel>();

        public ObservableCollection<OrderModel> ResolvedOrderIssues
        {
            get;
        } = new ObservableCollection<OrderModel>();

        // =====================================================
        // SECTION 3: SELECTED ORDER
        // =====================================================

        private OrderModel? _selectedOrder;

        public OrderModel? SelectedOrder
        {
            get => _selectedOrder;

            set
            {
                if (_selectedOrder == value)
                    return;

                _selectedOrder = value;

                OnPropertyChanged();
            }
        }

        // =====================================================
        // SECTION 4: LOADING STATE
        // =====================================================

        private bool _isLoading;

        public bool IsLoading
        {
            get => _isLoading;

            private set
            {
                if (_isLoading == value)
                    return;

                _isLoading = value;

                OnPropertyChanged();
            }
        }

        // =====================================================
        // SECTION 5: RESOLUTION STATE
        // =====================================================

        private bool _isResolving;

        public bool IsResolving
        {
            get => _isResolving;

            private set
            {
                if (_isResolving == value)
                    return;

                _isResolving = value;

                OnPropertyChanged();
            }
        }

        // =====================================================
        // SECTION 6: CONSTRUCTOR
        // =====================================================

        public ReportViewModel(ReportService reportService)
        {
            _reportService = reportService ??
                throw new ArgumentNullException(
                    nameof(reportService));
        }

        // =====================================================
        // SECTION 7: LOAD ORDER RECORDS
        // =====================================================

        public async Task LoadOrdersAsync()
        {
            if (IsLoading || IsResolving)
                return;

            IsLoading = true;

            try
            {
                // Retrieve all orders through ReportService.

                _allOrders =
                    await _reportService.GetOrdersAsync();

                // Populate both report collections.

                RefreshIssueCollections();

                // Calculate the latest order distribution.

                RefreshOrderStatusDistribution();
            }
            finally
            {
                IsLoading = false;
            }
        }

        // =====================================================
        // SECTION 8: REFRESH ISSUE COLLECTIONS
        // =====================================================

        private void RefreshIssueCollections()
        {
            // Retrieve filtered unresolved orders.

            var issues =
                _reportService.GetOrderIssues(_allOrders);

            // Retrieve filtered resolved orders.

            var resolvedIssues =
                _reportService.GetResolvedOrderIssues(
                    _allOrders);

            // Refresh unresolved order collection.

            OrderIssues.Clear();

            foreach (var order in issues)
            {
                OrderIssues.Add(order);
            }

            // Refresh resolved order collection.

            ResolvedOrderIssues.Clear();

            foreach (var order in resolvedIssues)
            {
                ResolvedOrderIssues.Add(order);
            }
        }

        // =====================================================
        // SECTION 9: SELECT ORDER ISSUE
        // =====================================================

        public void SelectOrderIssue(OrderModel order)
        {
            if (order == null)
            {
                throw new ArgumentNullException(
                    nameof(order));
            }

            if (order.IssueStatus != "Issue")
            {
                throw new InvalidOperationException(
                    "This order does not have an unresolved issue.");
            }

            SelectedOrder = order;
        }

        // =====================================================
        // SECTION 10: CLEAR SELECTED ORDER
        // =====================================================

        public void ClearSelectedOrder()
        {
            SelectedOrder = null;
        }

        // =====================================================
        // SECTION 11: RESOLVE SELECTED ORDER
        // =====================================================

        public async Task<bool> ResolveSelectedOrderAsync()
        {
            if (IsResolving || IsLoading)
                return false;

            var order = SelectedOrder;

            if (order == null)
            {
                throw new InvalidOperationException(
                    "Please select an order issue.");
            }

            IsResolving = true;

            try
            {
                // Request ReportService to resolve the issue.

                bool resolved =
                    await _reportService.ResolveOrderIssueAsync(
                        order);

                // Do not modify collections if the
                // database operation was unsuccessful.

                if (!resolved)
                    return false;

                // ReportService has already updated
                // the local OrderModel's IssueStatus.

                // Refresh both collections.

                RefreshIssueCollections();

                // Clear the selected order.

                SelectedOrder = null;

                // Recalculate the order distribution.
                // A resolved order will now be classified
                // as On Schedule or Delayed.

                RefreshOrderStatusDistribution();

                return true;
            }
            finally
            {
                IsResolving = false;
            }
        }

        // =====================================================
        // SECTION 12: TEAM PERFORMANCE COLLECTION
        // =====================================================

        public ObservableCollection<EmployeePerformanceModel>
            EmployeePerformance
        {
            get;
        } = new ObservableCollection<EmployeePerformanceModel>();

        // =====================================================
        // SECTION 13: TEAM PERFORMANCE LOADING STATE
        // =====================================================

        private bool _isLoadingEmployeePerformance;

        public bool IsLoadingEmployeePerformance
        {
            get => _isLoadingEmployeePerformance;

            private set
            {
                if (_isLoadingEmployeePerformance == value)
                    return;

                _isLoadingEmployeePerformance = value;

                OnPropertyChanged();
            }
        }

        // =====================================================
        // SECTION 14: LOAD TEAM PERFORMANCE
        // =====================================================

        public async Task LoadEmployeePerformanceAsync()
        {
            // Prevent duplicate loading requests.

            if (IsLoadingEmployeePerformance)
                return;

            IsLoadingEmployeePerformance = true;

            try
            {
                // Retrieve employee performance records
                // through ReportService.

                var employees =
                    await _reportService
                        .GetEmployeePerformanceAsync();

                // Clear existing records to prevent
                // duplicate employee entries.

                EmployeePerformance.Clear();

                // Populate the collection with the
                // latest calculated performance records.

                foreach (var employee in employees)
                {
                    EmployeePerformance.Add(employee);
                }
            }
            finally
            {
                IsLoadingEmployeePerformance = false;
            }
        }

        // =====================================================
        // SECTION 15: ORDER STATUS DISTRIBUTION
        // =====================================================

        private OrderStatusDistributionModel
            _orderStatusDistribution =
                new OrderStatusDistributionModel();

        public OrderStatusDistributionModel
            OrderStatusDistribution
        {
            get => _orderStatusDistribution;

            private set
            {
                if (_orderStatusDistribution == value)
                    return;

                _orderStatusDistribution = value;

                OnPropertyChanged();
            }
        }

        // =====================================================
        // SECTION 16: REFRESH ORDER STATUS DISTRIBUTION
        // =====================================================

        public void RefreshOrderStatusDistribution()
        {
            // Reuse the existing order records.
            // No additional database retrieval is required.

            OrderStatusDistribution =
                _reportService.GetOrderStatusDistribution(
                    _allOrders);
        }

        // =====================================================
        // SECTION 17: PROPERTY CHANGE NOTIFICATION
        // =====================================================

        public event PropertyChangedEventHandler?
            PropertyChanged;

        protected void OnPropertyChanged(
            [CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}