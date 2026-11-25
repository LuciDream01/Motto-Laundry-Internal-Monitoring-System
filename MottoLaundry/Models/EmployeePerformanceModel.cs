namespace MottoLaundry.Models
{
    public class EmployeePerformanceModel
    {
        // =====================================================
        // SECTION 1: EMPLOYEE INFORMATION
        // =====================================================

        public int EmployeeID { get; set; }

        public string EmployeeName { get; set; } = string.Empty;

        // =====================================================
        // SECTION 2: PROGRESS STAGE PERFORMANCE
        // =====================================================

        public int Washing { get; set; } = 0;

        public int Drying { get; set; } = 0;

        public int Folding { get; set; } = 0;

        public int Packing { get; set; } = 0;

        // =====================================================
        // SECTION 3: TOTAL PROCESSED ORDERS
        // =====================================================

        public int TotalProcessedOrders { get; set; } = 0;
    }
}