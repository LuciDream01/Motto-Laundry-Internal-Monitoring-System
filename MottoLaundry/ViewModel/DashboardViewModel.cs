
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MottoLaundry.Models;
using MottoLaundry.Services;

namespace MottoLaundry.ViewModel
{
    public class DashboardViewModel : INotifyPropertyChanged
    {
        private readonly DashboardService _dashboardService;

        // ==========================================
        // PROPERTY CHANGE NOTIFICATION
        // ==========================================

        public event PropertyChangedEventHandler?
            PropertyChanged;

        private void Notify(
            [CallerMemberName] string? property = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(property));
        }

        // ==========================================
        // CONSTRUCTORS
        // ==========================================

        public DashboardViewModel()
            : this(new DashboardService())
        {
        }

        public DashboardViewModel(
            DashboardService dashboardService)
        {
            _dashboardService = dashboardService ??
                throw new ArgumentNullException(
                    nameof(dashboardService));
        }

        // ==========================================
        // DASHBOARD METRICS
        // ==========================================

        private DashboardModel _metrics =
            new DashboardModel();

        public DashboardModel Metrics
        {
            get => _metrics;

            private set
            {
                _metrics = value;
                Notify();
            }
        }

        // ==========================================
        // ORDER ISSUES COLLECTION
        // ==========================================

        public ObservableCollection<OrderModel> OrderIssues
        {
            get;
        } = new ObservableCollection<OrderModel>();

        // ==========================================
        // RESOLVED ORDER ISSUES COLLECTION
        // ==========================================

        public ObservableCollection<OrderModel>
            ResolvedOrderIssues
        {
            get;
        } = new ObservableCollection<OrderModel>();

        // ==========================================
        // READY FOR PICKUP COLLECTION
        // ==========================================

        public ObservableCollection<OrderModel>
            ReadyForPickup
        {
            get;
        } = new ObservableCollection<OrderModel>();

        // ==========================================
        // TEAM PERFORMANCE COLLECTION
        // ==========================================

        public ObservableCollection<EmployeePerformanceModel>
            EmployeePerformance
        {
            get;
        } = new ObservableCollection<EmployeePerformanceModel>();

        // ==========================================
        // CURRENT DATE
        // ==========================================

        public string CurrentDate =>
            DateTime.Now.ToString("MMMM dd, yyyy");

        // ==========================================
        // LOADING STATE
        // ==========================================

        private bool _isLoading;

        public bool IsLoading
        {
            get => _isLoading;

            private set
            {
                _isLoading = value;
                Notify();
            }
        }

        // ==========================================
        // LOAD DASHBOARD DATA
        // ==========================================

        public async Task LoadDashboardAsync()
        {
            if (IsLoading)
                return;

            IsLoading = true;

            try
            {
                // Retrieve database records.

                var orders =
                    await _dashboardService.GetOrdersAsync();

                var employees =
                    await _dashboardService
                        .GetEmployeePerformanceAsync();

                // Calculate dashboard metrics.

                var metrics =
                    _dashboardService
                        .GetDashboardMetrics(orders);

                var issues =
                    _dashboardService.GetOrderIssues(orders);

                var resolved =
                    _dashboardService
                        .GetResolvedOrderIssues(orders);

                var pickup =
                    _dashboardService.GetReadyForPickup(orders);

                // Update KPI metrics.

                Metrics = metrics;

                // Update unresolved order issues.

                OrderIssues.Clear();

                foreach (var order in issues)
                {
                    OrderIssues.Add(order);
                }

                // Update resolved order issues.

                ResolvedOrderIssues.Clear();

                foreach (var order in resolved)
                {
                    ResolvedOrderIssues.Add(order);
                }

                // Update ready for pickup orders.

                ReadyForPickup.Clear();

                foreach (var order in pickup)
                {
                    ReadyForPickup.Add(order);
                }

                // Update employee performance.

                EmployeePerformance.Clear();

                foreach (var employee in employees)
                {
                    EmployeePerformance.Add(employee);
                }

                // Refresh current date.

                Notify(nameof(CurrentDate));
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
