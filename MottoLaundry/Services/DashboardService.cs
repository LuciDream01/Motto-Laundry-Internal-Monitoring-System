
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MottoLaundry.Models;
using MottoLaundry.Repository;

namespace MottoLaundry.Services
{
    public class DashboardService
    {
        private readonly ReportService _reportService;

        // ==========================================
        // CONSTRUCTORS
        // ==========================================

        public DashboardService()
            : this(new OrderRepository())
        {
        }

        public DashboardService(IOrderRepository repository)
        {
            _reportService = new ReportService(repository);
        }

        // ==========================================
        // RETRIEVE ORDERS
        // ==========================================

        public Task<List<OrderModel>> GetOrdersAsync()
        {
            return _reportService.GetOrdersAsync();
        }

        // ==========================================
        // DASHBOARD METRICS
        // ==========================================

        public DashboardModel GetDashboardMetrics(
            IEnumerable<OrderModel> orders)
        {
            if (orders == null)
                throw new ArgumentNullException(nameof(orders));

            var allOrders = orders.ToList();

            DateTime now = DateTime.Now;

            var activeOrders = allOrders
                .Where(order =>
                    !order.IsDispatched &&
                    !MatchesStatus(order, "Dispatched"))
                .ToList();

            // Calculate schedule status using separate
            // objects to preserve existing order data.

            var scheduleOrders = allOrders
                .Select(order => new OrderModel
                {
                    TrackingNumber = order.TrackingNumber,

                    IssueStatus = order.IssueStatus,

                    ScheduleStatus =
                        (order.DispatchedDate ?? now) >
                        order.CreatedAt.AddHours(
                            order.TurnaroundTime)
                            ? "Delayed"
                            : "On Schedule"
                })
                .ToList();

            var distribution = _reportService
                .GetOrderStatusDistribution(scheduleOrders);

            // Retrieve valid dispatched orders.

            var dispatched = allOrders
                .Where(order =>
                    order.IsDispatched &&
                    order.DispatchedDate.HasValue &&
                    order.DispatchedDate.Value >=
                        order.CreatedAt &&
                    order.DispatchedDate.Value <= now)
                .ToList();

            // ==========================================
            // WEEKLY TURNAROUND TREND
            // ==========================================

            DateTime weekStart = now.Date.AddDays(
                -((7 + (int)now.DayOfWeek -
                    (int)DayOfWeek.Monday) % 7));

            var trend = new List<DailyTurnaroundModel>();

            for (int i = 0; i < 7; i++)
            {
                DateTime day = weekStart.AddDays(i);

                var dailyOrders = dispatched
                    .Where(order =>
                        order.DispatchedDate!.Value.Date == day)
                    .ToList();

                trend.Add(new DailyTurnaroundModel
                {
                    Date = day,

                    CompletedOrders = dailyOrders.Count,

                    AverageHours = AverageHours(dailyOrders)
                });
            }

            // ==========================================
            // RETURN DASHBOARD DATA
            // ==========================================

            return new DashboardModel
            {
                AverageTurnaroundTime =
                    AverageHours(dispatched),

                TotalOrders =
                    distribution.TotalOrders,

                OnScheduleCount =
                    distribution.OnScheduleCount,

                DelayedCount =
                    distribution.DelayedCount,

                WithIssuesCount =
                    distribution.WithIssuesCount,

                OnSchedulePercentage =
                    distribution.OnSchedulePercentage,

                DelayedPercentage =
                    distribution.DelayedPercentage,

                WithIssuesPercentage =
                    distribution.WithIssuesPercentage,

                QueuedOrders = activeOrders.Count(order =>
                    MatchesStatus(order, "Queued")),

                InProgressOrders = activeOrders.Count(order =>
                    MatchesStatus(order, "In Progress")),

                CompletedOrders = activeOrders.Count(order =>
                    MatchesStatus(order, "Completed")),

                InStorageOrders = activeOrders.Count(order =>
                    MatchesStatus(order, "In Storage")),

                CompletedOrdersThisWeek =
                    trend.Sum(day => day.CompletedOrders),

                TurnaroundTrend = trend
            };
        }

        // ==========================================
        // AVERAGE TURNAROUND TIME
        // ==========================================

        private static double? AverageHours(
            List<OrderModel> orders)
        {
            return orders.Count == 0
                ? (double?)null
                : orders.Average(order =>
                    (order.DispatchedDate!.Value -
                     order.CreatedAt).TotalHours);
        }

        // ==========================================
        // TEAM PERFORMANCE
        // ==========================================

        public Task<List<EmployeePerformanceModel>>
            GetEmployeePerformanceAsync()
        {
            return _reportService
                .GetEmployeePerformanceAsync();
        }

        // ==========================================
        // UNRESOLVED ORDER ISSUES
        // ==========================================

        public List<OrderModel> GetOrderIssues(
            IEnumerable<OrderModel> orders)
        {
            return _reportService.GetOrderIssues(orders);
        }

        // ==========================================
        // RESOLVED ORDER ISSUES
        // ==========================================

        public List<OrderModel> GetResolvedOrderIssues(
            IEnumerable<OrderModel> orders)
        {
            return _reportService
                .GetResolvedOrderIssues(orders);
        }

        // ==========================================
        // READY FOR PICKUP
        // ==========================================

        public List<OrderModel> GetReadyForPickup(
            IEnumerable<OrderModel> orders)
        {
            return orders
                .Where(order =>
                    !order.IsDispatched &&
                    (
                        MatchesStatus(order, "Completed") ||
                        MatchesStatus(order, "In Storage")
                    ))
                .ToList();
        }

        // ==========================================
        // PICKUP WAITING DURATION
        // ==========================================

        public double? GetPickupWaitingHours(
            OrderModel order)
        {
            if (order.IsDispatched ||
                !MatchesStatus(order, "In Storage") ||
                !order.Packing.CompletedAt.HasValue)
            {
                return null;
            }

            double hours =
                (DateTime.Now -
                 order.Packing.CompletedAt.Value)
                .TotalHours;

            return hours >= 0
                ? hours
                : (double?)null;
        }

        // ==========================================
        // STATUS COMPARISON
        // ==========================================

        private static bool MatchesStatus(
            OrderModel order,
            string status)
        {
            return string.Equals(
                order.ServiceStatus?.Trim(),
                status,
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
