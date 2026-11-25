using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MottoLaundry.Models;
using MottoLaundry.Repository;

namespace MottoLaundry.Services
{
    public class ReportService
    {
        // =====================================================
        // SECTION 1: REPOSITORY
        // =====================================================

        private readonly IOrderRepository _repository;

        // =====================================================
        // SECTION 2: CONSTRUCTOR
        // =====================================================

        public ReportService(IOrderRepository repository)
        {
            _repository = repository ??
                throw new ArgumentNullException(nameof(repository));
        }

        // =====================================================
        // SECTION 3: RETRIEVE ALL ORDERS
        // =====================================================

        public async Task<List<OrderModel>> GetOrdersAsync()
        {
            return await _repository.GetOrdersAsync();
        }

        // =====================================================
        // SECTION 4: FILTER UNRESOLVED ORDER ISSUES
        // =====================================================

        public List<OrderModel> GetOrderIssues(
            IEnumerable<OrderModel> orders)
        {
            return orders
                .Where(order =>
                    order.IssueStatus == "Issue" &&
                    !string.IsNullOrWhiteSpace(order.Notes))
                .ToList();
        }

        // =====================================================
        // SECTION 5: FILTER RESOLVED ORDER ISSUES
        // =====================================================

        public List<OrderModel> GetResolvedOrderIssues(
            IEnumerable<OrderModel> orders)
        {
            return orders
                .Where(order =>
                    order.IssueStatus == "Resolved")
                .ToList();
        }

        // =====================================================
        // SECTION 6: RESOLVE ORDER ISSUE
        // =====================================================

        public async Task<bool> ResolveOrderIssueAsync(
            OrderModel order)
        {
            // Validate selected order.

            if (order == null)
            {
                throw new ArgumentNullException(nameof(order));
            }

            // Validate tracking number.

            if (string.IsNullOrWhiteSpace(order.TrackingNumber))
            {
                throw new InvalidOperationException(
                    "Tracking number is required.");
            }

            // Prevent normal or already resolved orders
            // from being resolved again.

            if (order.IssueStatus != "Issue")
            {
                throw new InvalidOperationException(
                    "This order does not have an unresolved issue.");
            }

            // Ensure the order has an existing note.

            if (string.IsNullOrWhiteSpace(order.Notes))
            {
                throw new InvalidOperationException(
                    "This order does not contain an issue note.");
            }

            // Request the repository to update the database.

            bool resolved =
                await _repository.ResolveOrderIssueAsync(
                    order.TrackingNumber.Trim());

            // Update the local model only when the
            // database operation succeeds.

            if (resolved)
            {
                order.IssueStatus = "Resolved";
            }

            return resolved;
        }

        // =====================================================
        // SECTION 7: RETRIEVE TEAM PERFORMANCE
        // =====================================================

        public async Task<List<EmployeePerformanceModel>>
            GetEmployeePerformanceAsync()
        {
            // Retrieve calculated employee performance
            // from the repository.
            //
            // All employees are included.
            // Employees without contributions have zero values.
            // Only dispatched orders contribute to performance.
            // Multiple stages within one order are supported.
            // Total Processed Orders counts unique orders.

            return await _repository
                .GetEmployeePerformanceAsync();
        }

        // =====================================================
        // SECTION 8: ORDER STATUS DISTRIBUTION
        // =====================================================

        public OrderStatusDistributionModel
            GetOrderStatusDistribution(
                IEnumerable<OrderModel> orders)
        {
            // Validate the supplied order collection.

            if (orders == null)
            {
                throw new ArgumentNullException(
                    nameof(orders));
            }

            // Initialize the distribution model.

            var distribution =
                new OrderStatusDistributionModel();

            // Classify each order into one category only.

            foreach (var order in orders)
            {
                // PRIORITY 1: WITH ISSUES
                //
                // Orders with unresolved issues are counted
                // under With Issues regardless of schedule.

                if (string.Equals(
                    order.IssueStatus,
                    "Issue",
                    StringComparison.OrdinalIgnoreCase))
                {
                    distribution.WithIssuesCount++;
                }

                // PRIORITY 2: DELAYED
                //
                // Orders without unresolved issues that
                // have exceeded their turnaround time.

                else if (string.Equals(
                    order.ScheduleStatus,
                    "Delayed",
                    StringComparison.OrdinalIgnoreCase))
                {
                    distribution.DelayedCount++;
                }

                // PRIORITY 3: ON SCHEDULE
                //
                // Orders without unresolved issues
                // that are classified as On Schedule.

                else if (string.Equals(
                    order.ScheduleStatus,
                    "On Schedule",
                    StringComparison.OrdinalIgnoreCase))
                {
                    distribution.OnScheduleCount++;
                }

                // Prevent unexpected schedule statuses
                // from silently producing incorrect reports.

                else
                {
                    throw new InvalidOperationException(
                        $"Unexpected schedule status for order " +
                        $"{order.TrackingNumber}: " +
                        $"{order.ScheduleStatus}");
                }

                // Count each successfully classified order once.

                distribution.TotalOrders++;
            }

            // Percentage calculations are automatically
            // handled by OrderStatusDistributionModel.

            return distribution;
        }
    }
}