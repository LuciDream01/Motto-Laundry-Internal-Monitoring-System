namespace MottoLaundry.Models
{
    public class OrderStatusDistributionModel
    {
        // =====================================================
        // SECTION 1: TOTAL ORDERS
        // =====================================================

        public int TotalOrders { get; set; } = 0;

        // =====================================================
        // SECTION 2: ORDER COUNTS
        // =====================================================

        public int OnScheduleCount { get; set; } = 0;

        public int DelayedCount { get; set; } = 0;

        public int WithIssuesCount { get; set; } = 0;

        // =====================================================
        // SECTION 3: PERCENTAGE CALCULATIONS
        // =====================================================

        public double OnSchedulePercentage =>
            TotalOrders == 0
                ? 0
                : (double)OnScheduleCount / TotalOrders * 100;

        public double DelayedPercentage =>
            TotalOrders == 0
                ? 0
                : (double)DelayedCount / TotalOrders * 100;

        public double WithIssuesPercentage =>
            TotalOrders == 0
                ? 0
                : (double)WithIssuesCount / TotalOrders * 100;
    }
}