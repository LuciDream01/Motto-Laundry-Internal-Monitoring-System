using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using MottoLaundry.Models;
using MottoLaundry.Repository;

namespace MottoLaundry.Services
{
    public class StatusMonitoringService
    {
        private readonly IOrderRepository _repository;

        private static readonly string[] StageNames =
        {
            "Washing",
            "Drying",
            "Folding",
            "Packing"
        };

        // =====================================================
        // SECTION 1: CONSTRUCTORS
        // =====================================================

        public StatusMonitoringService()
            : this(App.Services.GetRequiredService<IOrderRepository>())
        {
        }

        public StatusMonitoringService(
            IOrderRepository repository)
        {
            _repository = repository ??
                throw new ArgumentNullException(nameof(repository));
        }

        // =====================================================
        // SECTION 2: STORAGE LOCATION LOOKUP
        // =====================================================

        public Task<List<EmployeeModel>> GetActiveEmployeesAsync()
        {
            return _repository.GetActiveEmployeesAsync();
        }

        public async Task<List<StorageModel>>
            GetActiveStorageLocationsAsync()
        {
            return await _repository
                .GetActiveStorageLocationsAsync();
        }

        // =====================================================
        // SECTION 3: SCHEDULE STATUS
        // =====================================================

        public string CalculateScheduleStatus(OrderModel order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            DateTime deadline =
                order.CreatedAt.AddHours(order.TurnaroundTime);

            if (order.IsDispatched && !order.DispatchedDate.HasValue)
                return order.ScheduleStatus;

            DateTime referenceTime =
                order.DispatchedDate ?? DateTime.Now;

            return referenceTime > deadline
                ? "Delayed"
                : "On Schedule";
        }

        // =====================================================
        // SECTION 4: SERVICE STATUS
        // =====================================================

        public string CalculateServiceStatus(string[] statuses)
        {
            if (statuses == null || statuses.Length != 4)
            {
                throw new ArgumentException(
                    "Exactly four stages are required.");
            }

            string washing = statuses[0];
            string drying = statuses[1];
            string folding = statuses[2];
            string packing = statuses[3];

            // Packing completed:
            // Overall Service Status = In Storage

            if (packing == "Completed")
                return "In Storage";

            // Folding completed or Packing currently active:
            // Overall Service Status = Completed

            if (folding == "Completed")
                return "Completed";

            // Laundry processing has begun:
            // Overall Service Status = In Progress

            if (washing == "Current" ||
                washing == "Completed" ||
                drying == "Current" ||
                drying == "Completed" ||
                folding == "Current")
            {
                return "In Progress";
            }

            // No processing has started:
            // Overall Service Status = Queued

            return "Queued";
        }

        // =====================================================
        // SECTION 5: STAGE VALIDATION
        // =====================================================

        private static void ValidateStages(string[] statuses)
        {
            if (statuses == null || statuses.Length != 4)
            {
                throw new ArgumentException(
                    "Exactly four stages are required.");
            }

            int currentCount = 0;

            for (int i = 0; i < statuses.Length; i++)
            {
                string status = statuses[i];

                if (status != "Not Started" &&
                    status != "Current" &&
                    status != "Completed")
                {
                    throw new ArgumentException(
                        $"Invalid status for {StageNames[i]}.");
                }

                if (status == "Current")
                    currentCount++;

                // Previous stage must be completed
                // before proceeding to the next stage.

                if (i > 0 &&
                    status != "Not Started" &&
                    statuses[i - 1] != "Completed")
                {
                    throw new InvalidOperationException(
                        $"Complete {StageNames[i - 1]} " +
                        $"before starting {StageNames[i]}.");
                }
            }

            if (currentCount > 1)
            {
                throw new InvalidOperationException(
                    "Only one stage can be Current.");
            }
        }

        // =====================================================
        // SECTION 6: STORAGE DETAILS VALIDATION
        // =====================================================

        private async Task<StorageModel?> ValidateStorageDetailsAsync(
            string packingStatus,
            int? quantityOut,
            int? bagQuantity,
            int? storageId)
        {
            // ==========================================
            // STEP 1: VALIDATE QUANTITY OUT
            // ==========================================

            if (quantityOut.HasValue &&
                quantityOut.Value < 0)
            {
                throw new ArgumentException(
                    "Quantity Out cannot be negative.");
            }

            // ==========================================
            // STEP 2: VALIDATE BAG QUANTITY
            // ==========================================

            if (bagQuantity.HasValue &&
                bagQuantity.Value <= 0)
            {
                throw new ArgumentException(
                    "Quantity of Bags must be greater than zero.");
            }

            // ==========================================
            // STEP 3: PACKING NOT STARTED
            // ==========================================

            if (packingStatus == "Not Started")
            {
                if (quantityOut.HasValue ||
                    bagQuantity.HasValue ||
                    storageId.HasValue)
                {
                    throw new InvalidOperationException(
                        "Storage details cannot be entered " +
                        "before Packing starts.");
                }

                return null;
            }

            // ==========================================
            // STEP 4: PACKING CURRENT
            // ==========================================

            if (packingStatus == "Current")
            {
                if (storageId.HasValue)
                {
                    throw new InvalidOperationException(
                        "Complete Packing before assigning " +
                        "a storage location.");
                }

                // Quantity Out and Bag Quantity
                // may be entered while Packing is Current.

                return null;
            }

            // ==========================================
            // STEP 5: PACKING COMPLETED
            // ==========================================

            if (packingStatus == "Completed")
            {
                if (!quantityOut.HasValue)
                {
                    throw new InvalidOperationException(
                        "Quantity Out is required " +
                        "before completing Packing.");
                }

                if (!bagQuantity.HasValue)
                {
                    throw new InvalidOperationException(
                        "Quantity of Bags is required " +
                        "before completing Packing.");
                }

                if (!storageId.HasValue)
                {
                    throw new InvalidOperationException(
                        "Select a storage location " +
                        "before completing Packing.");
                }

                // Retrieve active storage locations.

                List<StorageModel> locations =
                    await _repository
                        .GetActiveStorageLocationsAsync();

                StorageModel? selectedStorage =
                    locations.FirstOrDefault(
                        storage =>
                            storage.StorageID == storageId.Value);

                if (selectedStorage == null)
                {
                    throw new InvalidOperationException(
                        "The selected storage location " +
                        "does not exist or is inactive.");
                }

                return selectedStorage;
            }

            throw new ArgumentException(
                "Invalid Packing status.");
        }

        // =====================================================
        // SECTION 7: EMPLOYEE NAME LOOKUP
        // =====================================================

        private async Task<int?[]> ResolveEmployeeNamesAsync(
            string[] statuses,
            string[] employees)
        {
            if (employees == null || employees.Length != 4)
            {
                throw new ArgumentException(
                    "Four employee inputs are required.");
            }

            var employeeIds = new int?[4];

            for (int i = 0; i < 4; i++)
            {
                string name = employees[i]?.Trim() ?? "";

                if (statuses[i] == "Not Started")
                {
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        throw new ArgumentException(
                            $"Clear the employee name for " +
                            $"{StageNames[i]} because this stage " +
                            "has not started.");
                    }

                    employeeIds[i] = null;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new ArgumentException(
                        $"Employee Name is required for " +
                        $"{StageNames[i]}.");
                }

                if (name.Length > 100)
                {
                    throw new ArgumentException(
                        $"Employee Name for {StageNames[i]} " +
                        "cannot exceed 100 characters.");
                }

                int? employeeId =
                    await _repository.GetActiveEmployeeIdByNameAsync(
                        name);

                if (!employeeId.HasValue)
                {
                    throw new InvalidOperationException(
                        $"Employee '{name}' does not exist " +
                        "or is inactive.");
                }

                employeeIds[i] = employeeId.Value;
            }

            return employeeIds;
        }

        // =====================================================
        // SECTION 8: UPDATE ORDER
        // =====================================================

        public async Task UpdateAsync(
            OrderModel order,
            string[] statuses,
            string[] employees,
            string notes,
            int? quantityOut,
            int? bagQuantity,
            int? storageId)
        {
            // ==========================================
            // STEP 1: VALIDATE SELECTED ORDER
            // ==========================================

            if (order == null)
            {
                throw new InvalidOperationException(
                    "Select an order first.");
            }

            if (order.IsDispatched)
            {
                throw new InvalidOperationException(
                    "Dispatched orders cannot be modified.");
            }

            // ==========================================
            // STEP 2: VALIDATE PROGRESS STAGES
            // ==========================================

            if (statuses == null)
            {
                throw new ArgumentNullException(
                    nameof(statuses));
            }

            statuses = statuses
                .Select(x => x?.Trim() ?? "")
                .ToArray();

            ValidateStages(statuses);

            // ==========================================
            // STEP 3: VALIDATE STORAGE DETAILS
            // ==========================================

            string packingStatus = statuses[3];

            StorageModel? selectedStorage =
                await ValidateStorageDetailsAsync(
                    packingStatus,
                    quantityOut,
                    bagQuantity,
                    storageId);

            // ==========================================
            // STEP 4: VALIDATE EMPLOYEES
            // ==========================================

            int?[] employeeIds =
                await ResolveEmployeeNamesAsync(
                    statuses,
                    employees);

            // ==========================================
            // STEP 5: VALIDATE NOTES
            // ==========================================

            if ((notes ?? "").Length > 500)
            {
                throw new ArgumentException(
                    "Notes cannot exceed 500 characters.");
            }

            // NEW: Normalize empty or whitespace-only notes.

            string normalizedNotes =
                string.IsNullOrWhiteSpace(notes)
                    ? ""
                    : notes;

            // ==========================================
            // STEP 6: CALCULATE SERVICE STATUS
            // ==========================================

            string serviceStatus =
                CalculateServiceStatus(statuses);

            // ==========================================
            // STEP 7: SAVE CHANGES TO SQL SERVER
            // ==========================================

            // The repository automatically updates
            // IssueStatus together with Remarks.

            await _repository.UpdateOrderStatusAsync(
                order.TrackingNumber,
                statuses,
                employeeIds,
                serviceStatus,
                normalizedNotes,
                quantityOut,
                bagQuantity,
                storageId);

            // ==========================================
            // STEP 8: UPDATE SHARED ORDER MODEL
            // ==========================================

            StageProgress[] stages =
            {
                order.Washing,
                order.Drying,
                order.Folding,
                order.Packing
            };

            for (int i = 0; i < 4; i++)
            {
                stages[i].Status = statuses[i];

                stages[i].EmployeeNameOrId =
                    statuses[i] == "Not Started"
                        ? ""
                        : employees[i]?.Trim() ?? "";
            }

            // Update order status and notes.

            order.ServiceStatus = serviceStatus;
            order.Notes = normalizedNotes;

            // Update storage details.

            order.QuantityOut = quantityOut;
            order.BagQuantity = bagQuantity;
            order.StorageID = storageId;

            order.StorageCode =
                selectedStorage?.StorageCode ?? "";

            // ==========================================
            // STEP 9: REFRESH DERIVED VALUES
            // ==========================================

            Refresh(order);

            // ==========================================
            // STEP 10: SYNCHRONIZE ISSUE STATUS
            // ==========================================

            await RefreshIssueStatusAsync(order);
        }

        // =====================================================
        // SECTION 8.1: REFRESH ISSUE STATUS
        // NEW FUNCTIONALITY
        // =====================================================

        public async Task RefreshIssueStatusAsync(
            OrderModel order)
        {
            if (order == null)
            {
                throw new ArgumentNullException(
                    nameof(order));
            }

            List<OrderModel> orders =
                await _repository.GetOrdersAsync();

            OrderModel? savedOrder =
                orders.FirstOrDefault(
                    item => string.Equals(
                        item.TrackingNumber,
                        order.TrackingNumber,
                        StringComparison.OrdinalIgnoreCase));

            if (savedOrder == null)
            {
                throw new InvalidOperationException(
                    "The order could not be retrieved " +
                    "while refreshing its issue status.");
            }

            // Synchronize the model with SQL Server.
            //
            // NULL     = No reported issue
            // Issue    = Unresolved order issue
            // Resolved = Previously resolved issue

            order.IssueStatus = savedOrder.IssueStatus;
            order.Notes = savedOrder.Notes;
        }

        // =====================================================
        // SECTION 9: REFRESH DISPLAY VALUES
        // =====================================================

        public void Refresh(OrderModel order)
        {
            if (order == null)
                return;

            order.ScheduleStatus =
                CalculateScheduleStatus(order);

            if (order.IsDispatched)
            {
                order.ServiceStatus = "Dispatched";
                order.ProgressStage = "Dispatched";
                return;
            }

            string washing = order.Washing.Status;
            string drying = order.Drying.Status;
            string folding = order.Folding.Status;
            string packing = order.Packing.Status;

            string[] statuses =
            {
                washing,
                drying,
                folding,
                packing
            };

            // Calculate the overall Service Status.

            order.ServiceStatus =
                CalculateServiceStatus(statuses);

            // Packing completed:
            // Service Status = In Storage
            // Progress Stage = Packing

            if (packing == "Completed")
            {
                order.ProgressStage = "Packing";
                return;
            }

            // Packing underway:
            // Service Status = Completed
            // Progress Stage = Packing

            if (packing == "Current")
            {
                order.ProgressStage = "Packing";
                return;
            }

            // Folding completed:
            // Service Status = Completed
            // Progress Stage = Folding

            if (folding == "Completed")
            {
                order.ProgressStage = "Folding";
                return;
            }

            if (folding == "Current")
            {
                order.ProgressStage = "Folding";
                return;
            }

            if (drying == "Current")
            {
                order.ProgressStage = "Drying";
                return;
            }

            if (drying == "Completed")
            {
                order.ProgressStage = "Drying";
                return;
            }

            if (washing == "Current")
            {
                order.ProgressStage = "Washing";
                return;
            }

            if (washing == "Completed")
            {
                order.ProgressStage = "Washing";
                return;
            }

            // All stages have not started.

            order.ProgressStage = "Pending";
        }

        // =====================================================
        // SECTION 10: DISPATCH
        // =====================================================

        public async Task DispatchAsync(OrderModel order)
        {
            // ==========================================
            // STEP 1: VALIDATE SELECTED ORDER
            // ==========================================

            if (order == null)
            {
                throw new InvalidOperationException(
                    "Select an order first.");
            }

            if (order.IsDispatched)
            {
                throw new InvalidOperationException(
                    "Order already dispatched.");
            }

            // ==========================================
            // STEP 2: VALIDATE PROGRESS STAGES
            // ==========================================

            if (!order.Washing.IsCompleted ||
                !order.Drying.IsCompleted ||
                !order.Folding.IsCompleted ||
                !order.Packing.IsCompleted)
            {
                throw new InvalidOperationException(
                    "Complete all four stages before dispatch.");
            }

            // ==========================================
            // STEP 3: VALIDATE QUANTITY OUT
            // ==========================================

            if (!order.QuantityOut.HasValue ||
                order.QuantityOut.Value < 0)
            {
                throw new InvalidOperationException(
                    "Enter and save a valid Quantity Out " +
                    "before dispatching.");
            }

            // ==========================================
            // STEP 4: VALIDATE BAG QUANTITY
            // ==========================================

            if (!order.BagQuantity.HasValue ||
                order.BagQuantity.Value <= 0)
            {
                throw new InvalidOperationException(
                    "Enter and save the Quantity of Bags " +
                    "before dispatching.");
            }

            // ==========================================
            // STEP 5: VALIDATE STORAGE LOCATION
            // ==========================================

            if (!order.StorageID.HasValue)
            {
                throw new InvalidOperationException(
                    "Select and save a storage location " +
                    "before dispatching.");
            }

            // ==========================================
            // STEP 6: DISPATCH IN SQL SERVER
            // ==========================================

            DateTime dispatchedDate =
                await _repository.DispatchOrderAsync(
                    order.TrackingNumber);

            // ==========================================
            // STEP 7: UPDATE SHARED ORDER MODEL
            // ==========================================

            order.DispatchedDate = dispatchedDate;
            order.ScheduleStatus = CalculateScheduleStatus(order);
            order.IsDispatched = true;
            order.ServiceStatus = "Dispatched";
            order.ProgressStage = "Dispatched";
        }

        // =====================================================
        // SECTION 11: PHOTO UPLOAD
        // =====================================================

        public async Task UploadPhotoAsync(
            OrderModel order,
            string sourcePath)
        {
            if (order == null)
            {
                throw new InvalidOperationException(
                    "Select an order first.");
            }

            if (order.IsDispatched)
            {
                throw new InvalidOperationException(
                    "Cannot upload to a dispatched order.");
            }

            if (!File.Exists(sourcePath))
            {
                throw new FileNotFoundException(
                    "Selected photo does not exist.");
            }

            string extension =
                Path.GetExtension(sourcePath).ToLowerInvariant();

            string[] allowed =
            {
                ".jpg", ".jpeg", ".png", ".bmp"
            };

            if (!allowed.Contains(extension))
            {
                throw new ArgumentException(
                    "Unsupported image format.");
            }

            string folder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "MottoLaundry",
                "OrderPhotos");

            Directory.CreateDirectory(folder);

            string filename =
                Guid.NewGuid().ToString("N") + extension;

            string destination =
                Path.Combine(folder, filename);

            File.Copy(sourcePath, destination);

            try
            {
                await _repository.AddOrderPhotoAsync(
                    order.TrackingNumber,
                    destination);

                order.PhotoPath = destination;
            }
            catch
            {
                if (File.Exists(destination))
                    File.Delete(destination);

                throw;
            }
        }

        // =====================================================
        // SECTION 12: RETRIEVE ORDER PHOTOS
        // =====================================================

        public async Task RemoveOrderPhotoAsync(
            OrderModel order,
            int photoId)
        {
            if (order == null || order.IsDispatched)
                throw new InvalidOperationException(
                    "Photos cannot be removed from a dispatched order.");

            if (string.IsNullOrWhiteSpace(order.TrackingNumber) || photoId <= 0)
                throw new ArgumentException("Invalid order or photo.");

            await _repository.RemoveOrderPhotoAsync(order.TrackingNumber, photoId);
        }

        public async Task<List<OrderPhotoModel>>
            GetOrderPhotosAsync(OrderModel order)
        {
            // ==========================================
            // STEP 1: VALIDATE SELECTED ORDER
            // ==========================================

            if (order == null)
            {
                throw new InvalidOperationException(
                    "Select an order first.");
            }

            if (string.IsNullOrWhiteSpace(
                order.TrackingNumber))
            {
                throw new InvalidOperationException(
                    "The selected order has no tracking number.");
            }

            // ==========================================
            // STEP 2: RETRIEVE ALL ORDER PHOTOS
            // ==========================================

            // Dispatched orders are intentionally allowed.
            // Employees must still be able to view
            // previously uploaded photographic records.

            List<OrderPhotoModel> photos =
                await _repository.GetOrderPhotosAsync(
                    order.TrackingNumber);

            // ==========================================
            // STEP 3: RETURN PHOTO COLLECTION
            // ==========================================

            return photos;
        }
    }
}