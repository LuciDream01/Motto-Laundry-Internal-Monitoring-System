
using System;
using System.Collections.Generic;

namespace MottoLaundry.Models
{
    public class DashboardModel
    {
        // ==========================================
        // KPI METRICS
        // ==========================================

        public double? AverageTurnaroundTime { get; set; }

        public double OnSchedulePercentage { get; set; }

        public double DelayedPercentage { get; set; }

        public double WithIssuesPercentage { get; set; }

        // ==========================================
        // ORDER STATUS DISTRIBUTION
        // ==========================================

        public int TotalOrders { get; set; }

        public int OnScheduleCount { get; set; }

        public int DelayedCount { get; set; }

        public int WithIssuesCount { get; set; }

        // ==========================================
        // ACTIVE ORDER DISTRIBUTION
        // ==========================================

        public int QueuedOrders { get; set; }

        public int InProgressOrders { get; set; }

        public int CompletedOrders { get; set; }

        public int InStorageOrders { get; set; }

        public int TotalActiveOrders =>
            QueuedOrders +
            InProgressOrders +
            CompletedOrders +
            InStorageOrders;

        // ==========================================
        // TURNAROUND TIME TREND
        // ==========================================

        public int CompletedOrdersThisWeek { get; set; }

        public List<DailyTurnaroundModel> TurnaroundTrend
        {
            get;
            set;
        } = new List<DailyTurnaroundModel>();
    }

    public class DailyTurnaroundModel
    {
        public DateTime Date { get; set; }

        public string Day => Date.ToString("ddd");

        public double? AverageHours { get; set; }

        public int CompletedOrders { get; set; }
    }
}
