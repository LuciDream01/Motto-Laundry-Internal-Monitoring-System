using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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
        private readonly ReportPeriodService _periodService;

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
            : this(reportService, new ReportPeriodService())
        {
        }

        public ReportViewModel(ReportService reportService, ReportPeriodService periodService)
        {
            _periodService = periodService ??
                throw new ArgumentNullException(nameof(periodService));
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

                _reportAsOf = DateTime.Now;

                // Populate both report collections.

                RefreshIssueCollections();

                // Calculate the latest order distribution.

                RefreshOrderStatusDistribution();
                NotifyOverview();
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
                _reportService.GetOrderIssues(CurrentIntakeOrders);

            // Retrieve filtered resolved orders.

            var resolvedIssues =
                _reportService.GetResolvedOrderIssues(
                    CurrentIntakeOrders);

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
                NotifyOverview();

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

                EmployeePerformance.Clear();

                var employees =
                    await _periodService.GetEmployeePerformanceAsync(
                        PeriodStart, PeriodEnd);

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
                    CurrentIntakeOrders);
        }

        // =====================================================
        // REPORTS OVERVIEW - CALENDAR PERIOD FILTERS
        // =====================================================

        private string _reportingPeriod = "Weekly";
        private DateTime _reportAsOf = DateTime.Now;
        private DateTime _reportDate = DateTime.Today;

        public DateTime ReportDate => _reportDate;

        public string ReportingPeriod => _reportingPeriod;

        // Export file names use the same calendar boundaries as the report.
        public DateTime ExportPeriodStart => PeriodStart;
        public DateTime ExportPeriodEndInclusive => PeriodEnd.AddDays(-1);

        private DateTime PeriodStart => _reportingPeriod switch
        {
            "Daily" => _reportDate.Date,
            "Monthly" => new DateTime(_reportDate.Year, _reportDate.Month, 1),
            _ => _reportDate.Date.AddDays(-((int)_reportDate.DayOfWeek + 6) % 7)
        };

        private DateTime PeriodEnd => _reportingPeriod switch
        {
            "Daily" => PeriodStart.AddDays(1),
            "Monthly" => PeriodStart.AddMonths(1),
            _ => PeriodStart.AddDays(7)
        };

        private DateTime PreviousStart => _reportingPeriod switch
        {
            "Daily" => PeriodStart.AddDays(-1),
            "Monthly" => PeriodStart.AddMonths(-1),
            _ => PeriodStart.AddDays(-7)
        };

        public string ReportingDateDisplay => _reportingPeriod == "Daily"
            ? PeriodStart.ToString("MMM dd, yyyy")
            : PeriodStart.Year != PeriodEnd.AddDays(-1).Year
                ? $"{PeriodStart:MMM dd, yyyy} – {PeriodEnd.AddDays(-1):MMM dd, yyyy}"
                : $"{PeriodStart:MMM dd} – {PeriodEnd.AddDays(-1):MMM dd, yyyy}";

        public void SetReportingPeriod(string period)
        {
            SetReportingPeriod(period, _reportDate);
        }

        public void SetReportingPeriod(string period, DateTime reportDate)
        {
            if (period != "Daily" && period != "Weekly" && period != "Monthly")
                throw new ArgumentException("Invalid reporting period.", nameof(period));

            if (reportDate.Date > DateTime.Today)
                throw new ArgumentException("Select today or an earlier date.", nameof(reportDate));

            _reportingPeriod = period;
            _reportDate = reportDate.Date;
            _reportAsOf = DateTime.Now;
            RefreshIssueCollections();
            RefreshOrderStatusDistribution();
            NotifyOverview();
        }

        // Issue percentages use orders received in the period.
        // Schedule performance uses actual dispatch dates.
        // Previous-period classifications reflect current stored order state.
        private List<OrderModel> IntakeOrders(DateTime start, DateTime end) =>
            _allOrders.Where(o => o.CreatedAt >= start && o.CreatedAt < end &&
                o.CreatedAt <= _reportAsOf).ToList();

        private List<OrderModel> CurrentIntakeOrders => IntakeOrders(PeriodStart, PeriodEnd);
        private List<OrderModel> PreviousIntakeOrders => IntakeOrders(PreviousStart, PeriodStart);

        public sealed class CompletedOrderRecord
        {
            public string TrackingNumber { get; set; } = "";
            public string Service { get; set; } = "";
            public string CustomerName { get; set; } = "";
            public string ServiceCode { get; set; } = "";
            public int QuantityIn { get; set; }
            public string Status { get; set; } = "";
            public string IssueNote { get; set; } = "";
            public double Load { get; set; }
            public DateTime IntakeDate { get; set; }
            public DateTime DispatchedDate { get; set; }
            public double Hours { get; set; }
        }

        // Use the same eligible dispatched orders for the schedule KPIs,
        // turnaround analytics and order record.
        private List<OrderModel> DispatchedOrders(DateTime start, DateTime end) =>
            _allOrders.Where(o => o.IsDispatched && o.DispatchedDate.HasValue &&
                o.DispatchedDate.Value >= o.CreatedAt && o.DispatchedDate.Value >= start &&
                o.DispatchedDate.Value < end && o.DispatchedDate.Value <= _reportAsOf)
                .ToList();

        private List<OrderModel> CurrentDispatchedOrders => DispatchedOrders(PeriodStart, PeriodEnd);
        private List<OrderModel> PreviousDispatchedOrders => DispatchedOrders(PreviousStart, PeriodStart);

        private List<CompletedOrderRecord> GetCompletedRecords(DateTime start, DateTime end) =>
            DispatchedOrders(start, end)
                .OrderByDescending(o => o.DispatchedDate)
                .Select(o => new CompletedOrderRecord
                {
                    TrackingNumber = o.TrackingNumber,
                    CustomerName = o.CustomerName,
                    ServiceCode = o.ServiceCode,
                    QuantityIn = o.QuantityIn,
                    Status = o.ServiceStatus,
                    IssueNote = o.Notes ?? "",
                    Service = string.IsNullOrWhiteSpace(o.ServiceName) ? o.ServiceCode : o.ServiceName,
                    Load = o.Load,
                    IntakeDate = o.CreatedAt,
                    DispatchedDate = o.DispatchedDate.Value,
                    Hours = (o.DispatchedDate.Value - o.CreatedAt).TotalHours
                }).ToList();

        public IReadOnlyList<CompletedOrderRecord> CompletedOrderRecords =>
            GetCompletedRecords(PeriodStart, PeriodEnd);

        public int CompletedOrderCount => CompletedOrderRecords.Count;

        // Only Full Service orders contribute to turnaround analytics.
        // Keep the order record and other report metrics unfiltered.
        private static double? AverageHours(IReadOnlyList<CompletedOrderRecord> records) =>
            records.Where(o => string.Equals(o.ServiceCode?.Trim(),
                    "FS", StringComparison.OrdinalIgnoreCase))
                .Select(o => (double?)o.Hours)
                .Average();

        public string AverageTurnaroundDisplay => AverageHours(CompletedOrderRecords) is double hours
            ? $"{hours:0.##} Hours" : "—";

        private static bool IsIssue(OrderModel order) => order.IssueStatus == "Issue";

        private static bool IsDelayed(OrderModel order) =>
            order.DispatchedDate.HasValue &&
            order.DispatchedDate.Value > order.CreatedAt.AddHours(order.TurnaroundTime);

        private static double? Percentage(List<OrderModel> orders, Func<OrderModel, bool> predicate) =>
            orders.Count == 0 ? (double?)null : 100.0 * orders.Count(predicate) / orders.Count;

        private static string FormatPercentage(double? value) => value.HasValue ? $"{value.Value:0.#}%" : "—";
        // Schedule and issue reporting are independent metrics.
        private static bool IsOnSchedule(OrderModel order) => !IsDelayed(order);

        public string OnScheduleDisplay => FormatPercentage(Percentage(CurrentDispatchedOrders, IsOnSchedule));
        public string DelayedDisplay => FormatPercentage(Percentage(CurrentDispatchedOrders, IsDelayed));
        public string IssuesDisplay => FormatPercentage(Percentage(CurrentIntakeOrders, IsIssue));

        private static string Compare(double? current, double? previous, string unit)
        {
            if (!current.HasValue || !previous.HasValue)
                return "No Comparison Data";
            double difference = current.Value - previous.Value;
            return $"{difference:+0.##;-0.##;0} {unit} Vs Previous";
        }

        public string AverageComparison => Compare(AverageHours(CompletedOrderRecords),
            AverageHours(GetCompletedRecords(PreviousStart, PeriodStart)), "Hrs");
        public string OnScheduleComparison => Compare(Percentage(CurrentDispatchedOrders, IsOnSchedule),
            Percentage(PreviousDispatchedOrders, IsOnSchedule), "Pp");
        public string DelayedComparison => Compare(Percentage(CurrentDispatchedOrders, IsDelayed),
            Percentage(PreviousDispatchedOrders, IsDelayed), "Pp");
        public string IssuesComparison => Compare(Percentage(CurrentIntakeOrders, IsIssue),
            Percentage(PreviousIntakeOrders, IsIssue), "Pp");

        // Chart buckets follow the same intake and dispatch rules as the KPIs.
        public sealed class ReportChartPoint
        {
            public string Label { get; set; } = "";
            public double? AverageHours { get; set; }
            public int OnSchedule { get; set; }
            public int Delayed { get; set; }
            public int Issues { get; set; }
            public int Completed { get; set; }
        }

        public IReadOnlyList<ReportChartPoint> ChartPoints
        {
            get
            {
                var points = new List<ReportChartPoint>();
                var intake = CurrentIntakeOrders;
                var schedule = CurrentDispatchedOrders;
                var completed = CompletedOrderRecords;
                for (DateTime start = PeriodStart; start < PeriodEnd;)
                {
                    DateTime end = ReportingPeriod == "Daily" ? start.AddHours(4)
                        : start.AddDays(ReportingPeriod == "Monthly" ? 7 : 1);
                    if (end > PeriodEnd) end = PeriodEnd;
                    DateTime from = start, to = end;
                    var orders = intake.Where(o => o.CreatedAt >= from && o.CreatedAt < to).ToList();
                    var dispatched = completed.Where(o => o.DispatchedDate >= from && o.DispatchedDate < to).ToList();
                    var scheduleOrders = schedule.Where(o => o.DispatchedDate.HasValue &&
                        o.DispatchedDate.Value >= from && o.DispatchedDate.Value < to).ToList();
                    points.Add(new ReportChartPoint
                    {
                        Label = ReportingPeriod == "Daily" ? start.ToString("HH:mm")
                            : ReportingPeriod == "Weekly" ? start.ToString("ddd")
                            : $"{start.Day}–{end.AddDays(-1).Day}",
                        AverageHours = AverageHours(dispatched),
                        Completed = dispatched.Count,
                        OnSchedule = scheduleOrders.Count(IsOnSchedule),
                        Delayed = scheduleOrders.Count(IsDelayed),
                        Issues = orders.Count(IsIssue)
                    });
                    start = end;
                }
                return points;
            }
        }

        private void NotifyOverview()
        {
            OnPropertyChanged(nameof(ChartPoints));
            OnPropertyChanged(nameof(ReportingPeriod));
            OnPropertyChanged(nameof(ReportDate));
            OnPropertyChanged(nameof(ReportingDateDisplay));
            OnPropertyChanged(nameof(CompletedOrderRecords));
            OnPropertyChanged(nameof(CompletedOrderCount));
            OnPropertyChanged(nameof(AverageTurnaroundDisplay));
            OnPropertyChanged(nameof(OnScheduleDisplay));
            OnPropertyChanged(nameof(DelayedDisplay));
            OnPropertyChanged(nameof(IssuesDisplay));
            OnPropertyChanged(nameof(AverageComparison));
            OnPropertyChanged(nameof(OnScheduleComparison));
            OnPropertyChanged(nameof(DelayedComparison));
            OnPropertyChanged(nameof(IssuesComparison));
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