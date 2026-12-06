using System.Collections.Generic;
using System.Threading.Tasks;
using MottoLaundry.Models;

namespace MottoLaundry.Repository
{
    public interface IOrderRepository
    {
        // =====================================================
        // ORDER MANAGEMENT
        // =====================================================

        Task<int> AddOrderAsync(OrderModel order);

        Task<List<OrderModel>> GetOrdersAsync();

        Task UpdateOrderDetailsAsync(OrderModel order);

        Task DeleteOrderAsync(string trackingNumber);

        // =====================================================
        // VALIDATION
        // =====================================================

        Task<bool> TrackingNumberExistsAsync(
            string trackingNumber);

        Task<bool> ServiceCodeExistsAsync(
            string serviceCode);

        Task<List<string>> GetServiceCodesAsync();

        Task<List<ServiceModel>> GetServicesAsync();

        // =====================================================
        // STATUS MONITORING
        // =====================================================

        Task UpdateOrderStatusAsync(
            string trackingNumber,
            string[] statuses,
            int?[] employeeIds,
            string serviceStatus,
            string notes,
            int? quantityOut,
            int? bagQuantity,
            int? storageId);

        Task<System.DateTime> DispatchOrderAsync(
            string trackingNumber);

        // =====================================================
        // EMPLOYEE MANAGEMENT
        // =====================================================

        Task<List<EmployeeModel>> GetActiveEmployeesAsync();

        Task<bool> ActiveEmployeeExistsAsync(
            int employeeId);

        Task<int?> GetActiveEmployeeIdByNameAsync(
            string employeeName);

        Task<string> GetEmployeeNameByIdAsync(
            int employeeId);

        // =====================================================
        // STORAGE MANAGEMENT
        // =====================================================

        Task<List<StorageModel>>
            GetActiveStorageLocationsAsync();

        // =====================================================
        // PHOTO MANAGEMENT
        // =====================================================

        Task AddOrderPhotoAsync(
            string trackingNumber,
            string photoPath);

        Task RemoveOrderPhotoAsync(
            string trackingNumber,
            int photoId);

        Task<List<OrderPhotoModel>> GetOrderPhotosAsync(
            string trackingNumber);

        // =====================================================
        // REPORT - ORDER ISSUE RESOLUTION
        // =====================================================

        Task<bool> ResolveOrderIssueAsync(
            string trackingNumber);

        // =====================================================
        // REPORT - TEAM PERFORMANCE
        // =====================================================

        Task<List<EmployeePerformanceModel>>
            GetEmployeePerformanceAsync();

        Task<List<EmployeePerformanceModel>> GetEmployeePerformanceAsync(
            System.DateTime periodStart,
            System.DateTime periodEnd);
    }
}
