using System;
using System.Net.Mail;
using System.Threading.Tasks;
using MottoLaundry.Models;
using MottoLaundry.Repository;

namespace MottoLaundry.Services
{
    public class OrderService
    {
        private readonly IOrderRepository _repository;

        private readonly TrackingNumberService
            _trackingNumberService;

        private readonly ServiceCodeService
            _serviceCodeService;

        private bool _serviceCodesLoaded;

        public OrderService(
            IOrderRepository repository,
            TrackingNumberService trackingNumberService,
            ServiceCodeService serviceCodeService)
        {
            _repository = repository;
            _trackingNumberService = trackingNumberService;
            _serviceCodeService = serviceCodeService;
        }

        // ==========================================
        // LOAD SERVICE CODES
        // ==========================================

        public async Task LoadServiceCodesAsync()
        {
            var codes =
                await _repository.GetServiceCodesAsync();

            _serviceCodeService.LoadServiceCode(codes);

            _serviceCodesLoaded = true;
        }

        // ==========================================
        // SHARED ORDER VALIDATION
        // ==========================================

        private async Task ValidateOrderAsync(
            OrderModel order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            order.TrackingNumber =
                (order.TrackingNumber ?? "")
                .Trim()
                .ToUpperInvariant();

            order.CustomerName =
                (order.CustomerName ?? "").Trim();

            order.CustomerEmail =
                (order.CustomerEmail ?? "").Trim();

            order.ServiceCode =
                (order.ServiceCode ?? "")
                .Trim()
                .ToUpperInvariant();

            // Tracking number validation

            if (!_trackingNumberService.isValidFormat(
                order.TrackingNumber))
            {
                throw new ArgumentException(
                    "Tracking number must follow TRK-##### format.");
            }

            // Customer name validation

            if (string.IsNullOrWhiteSpace(order.CustomerName)
                || order.CustomerName.Length > 100)
            {
                throw new ArgumentException(
                    "Customer name must be 1 to 100 characters.");
            }

            string nameError =
                CustomerNameService.GetValidationError(order.CustomerName);

            if (!string.IsNullOrEmpty(nameError))
            {
                throw new ArgumentException(nameError);
            }

            // Customer email validation

            if (!string.IsNullOrWhiteSpace(order.CustomerEmail))
            {
                if (order.CustomerEmail.Length > 254)
                {
                    throw new ArgumentException(
                        "Email must not exceed 254 characters.");
                }

                if (!MailAddress.TryCreate(
                        order.CustomerEmail,
                        out var emailAddress)
                    || emailAddress.Address != order.CustomerEmail)
                {
                    throw new ArgumentException(
                        "Please enter a valid email address.");
                }
            }

            // Load validation

            if (double.IsNaN(order.Load)
                || double.IsInfinity(order.Load)
                || order.Load <= 0
                || order.Load > 99999999.99)
            {
                throw new ArgumentException(
                    "Invalid load quantity.");
            }

            decimal load = Convert.ToDecimal(order.Load);

            if (load != Math.Round(load, 2))
            {
                throw new ArgumentException(
                    "Load must have at most two decimal places.");
            }

            // Quantity In validation

            if (order.QuantityIn <= 0)
            {
                throw new ArgumentException(
                    "Quantity In must be greater than zero.");
            }

            // Turnaround Time validation

            if (order.TurnaroundTime <= 0)
            {
                throw new ArgumentException(
                    "Turnaround Time must be greater than zero.");
            }

            // Service code validation

            if (!_serviceCodesLoaded)
            {
                await LoadServiceCodesAsync();
            }

            if (!_serviceCodeService.IsValidServiceCode(
                order.ServiceCode))
            {
                throw new ArgumentException(
                    "Invalid service code.");
            }
        }

        // ==========================================
        // ADD NEW ORDER
        // ==========================================

        public async Task<int> AddOrderAsync(
            OrderModel order)
        {
            await ValidateOrderAsync(order);

            bool trackingExists =
                await _repository.TrackingNumberExistsAsync(
                    order.TrackingNumber);

            if (trackingExists)
            {
                throw new InvalidOperationException(
                    "Tracking number already exists.");
            }

            // System-defined initial values

            order.ServiceStatus = "Queued";
            order.ScheduleStatus = "On Schedule";
            order.ProgressStage = "Pending";
            order.IsDispatched = false;
            order.CreatedAt = DateTime.Now;

            order.QuantityOut = null;
            order.StorageID = null;

            return await _repository.AddOrderAsync(order);
        }

        // ==========================================
        // UPDATE EXISTING ORDER
        // ==========================================

        public async Task UpdateOrderAsync(
            OrderModel order)
        {
            await ValidateOrderAsync(order);

            await _repository.UpdateOrderDetailsAsync(order);
        }

        // ==========================================
        // DELETE EXISTING ORDER
        // ==========================================

        public Task DeleteOrderAsync(
            string trackingNumber)
        {
            trackingNumber =
                (trackingNumber ?? "")
                .Trim()
                .ToUpperInvariant();

            if (!_trackingNumberService.isValidFormat(
                trackingNumber))
            {
                throw new ArgumentException(
                    "Invalid tracking number.");
            }

            return _repository.DeleteOrderAsync(
                trackingNumber);
        }
    }
}
