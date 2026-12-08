using System;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using MottoLaundry.Models;
using MottoLaundry.Repository;
using MottoLaundry.Services;

namespace MottoLaundry.ViewModel
{
    public class CustomerRecordViewModel : INotifyPropertyChanged
    {
        // ==========================================
        // DEPENDENCIES
        // ==========================================

        private readonly OrderService _orderService;
        private readonly IOrderRepository _repository;

        // ==========================================
        // INPUT FIELDS
        // ==========================================

        private string _trackingNumber = string.Empty;
        private string _customerName = string.Empty;
        private string _customerEmail = string.Empty;
        private string _serviceCode = string.Empty;

        private string _loadInput = string.Empty;
        private string _quantityIn = string.Empty;
        private string _turnaroundTime = string.Empty;

        private bool _isSaving;
        private bool _isUpdating;
        private bool _isLoadingServices;

        public ObservableCollection<OrderModel> Orders { get; }
            = new ObservableCollection<OrderModel>();

        public ObservableCollection<ServiceModel> AvailableServices { get; }
            = new ObservableCollection<ServiceModel>();

        public event PropertyChangedEventHandler? PropertyChanged;

        // ==========================================
        // PROPERTIES
        // ==========================================

        public string TrackingNumber
        {
            get => _trackingNumber;
            set
            {
                if (_trackingNumber != value)
                {
                    _trackingNumber = value;
                    OnPropertyChanged();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string CustomerName
        {
            get => _customerName;
            set
            {
                if (_customerName != value)
                {
                    _customerName = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(CustomerNameError));
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string CustomerNameError =>
            string.IsNullOrEmpty(CustomerName)
                ? string.Empty
                : CustomerNameService.GetValidationError(CustomerName);

        public string CustomerEmail
        {
            get => _customerEmail;
            set
            {
                if (_customerEmail != value)
                {
                    _customerEmail = value;
                    OnPropertyChanged();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string ServiceCode
        {
            get => _serviceCode;
            set
            {
                if (_serviceCode != (value ?? string.Empty))
                {
                    _serviceCode = value ?? string.Empty;
                    OnPropertyChanged();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string LoadInput
        {
            get => _loadInput;
            set
            {
                if (_loadInput != value)
                {
                    _loadInput = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(Load));
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        // Preserve compatibility with existing views.

        public double Load
        {
            get => double.TryParse(
                LoadInput, out double load)
                    ? load : 0;

            set => LoadInput = value.ToString();
        }

        public string QuantityIn
        {
            get => _quantityIn;
            set
            {
                if (_quantityIn != value)
                {
                    _quantityIn = value;
                    OnPropertyChanged();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string TurnaroundTime
        {
            get => _turnaroundTime;
            set
            {
                if (_turnaroundTime != value)
                {
                    _turnaroundTime = value;
                    OnPropertyChanged();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool IsUpdating
        {
            get => _isUpdating;
            private set
            {
                if (_isUpdating != value)
                {
                    _isUpdating = value;
                    OnPropertyChanged();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public ICommand SaveCommand { get; }

        // ==========================================
        // CONSTRUCTOR
        // ==========================================

        public CustomerRecordViewModel()
        {
            _repository = App.Services.GetRequiredService<IOrderRepository>();

            var trackingService =
                new TrackingNumberService();

            var serviceCodeService =
                new ServiceCodeService();

            _orderService = new OrderService(
                _repository,
                trackingService,
                serviceCodeService);

            SaveCommand = new RelayCommand(
                async () => await ExecuteSaveAsync(),
                CanSave);

            _ = LoadOrdersAsync();
        }

        // ==========================================
        // LOAD AVAILABLE SERVICES
        // ==========================================

        public async Task LoadServicesAsync()
        {
            if (_isLoadingServices)
                return;

            _isLoadingServices = true;

            CommandManager.InvalidateRequerySuggested();

            string selectedCode = ServiceCode;

            try
            {
                var services =
                    await _repository.GetServicesAsync();

                AvailableServices.Clear();

                foreach (var service in services)
                {
                    AvailableServices.Add(service);
                }

                ServiceCode = AvailableServices.FirstOrDefault(service =>
                    string.Equals(service.ServiceCode, selectedCode,
                        StringComparison.OrdinalIgnoreCase))?.ServiceCode
                    ?? string.Empty;
            }
            catch (Exception ex)
            {
                AvailableServices.Clear();
                ServiceCode = string.Empty;

                MessageBox.Show(
                    $"Unable to load services:\n{ex.Message}",
                    "Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                _isLoadingServices = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        // ==========================================
        // LOAD EXISTING ORDERS
        // ==========================================

        public async Task LoadOrdersAsync()
        {
            try
            {
                var existingOrders =
                    await _repository.GetOrdersAsync();

                Orders.Clear();

                foreach (var order in existingOrders)
                {
                    Orders.Add(order);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to load orders:\n{ex.Message}",
                    "Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ==========================================
        // SAVE NEW ORDER
        // ==========================================

        private async Task ExecuteSaveAsync()
        {
            if (_isSaving || !CanSave())
                return;

            _isSaving = true;

            CommandManager.InvalidateRequerySuggested();

            try
            {
                var newOrder = new OrderModel
                {
                    TrackingNumber = TrackingNumber,

                    CustomerName = CustomerName,

                    CustomerEmail = CustomerEmail,

                    ServiceCode = ServiceCode,

                    Load = double.Parse(LoadInput),

                    QuantityIn = int.Parse(QuantityIn),

                    TurnaroundTime =
                        int.Parse(TurnaroundTime)
                };

                int orderId =
                    await _orderService.AddOrderAsync(
                        newOrder);

                MessageBox.Show(
                    $"Order successfully saved!\n" +
                    $"Order ID: {orderId}\n" +
                    $"Tracking Number: {newOrder.TrackingNumber}",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                ResetForm();

                await LoadOrdersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unable to save order:\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                _isSaving = false;

                CommandManager.InvalidateRequerySuggested();
            }
        }

        // ==========================================
        // RESET FORM
        // ==========================================

        private void ResetForm()
        {
            TrackingNumber = string.Empty;
            CustomerName = string.Empty;
            CustomerEmail = string.Empty;
            ServiceCode = string.Empty;
            LoadInput = string.Empty;
            QuantityIn = string.Empty;
            TurnaroundTime = string.Empty;
        }

        // ==========================================
        // UPDATE EXISTING ORDER
        // ==========================================

        public async Task UpdateOrderAsync(
            OrderModel updatedOrder)
        {
            if (updatedOrder == null)
            {
                throw new ArgumentNullException(
                    nameof(updatedOrder));
            }

            if (IsUpdating || _isSaving)
            {
                throw new InvalidOperationException(
                    "Another order operation is in progress.");
            }

            IsUpdating = true;

            try
            {
                // Pass the updated order to OrderService.
                // OrderService validates the information
                // before sending it to OrderRepository.

                await _orderService.UpdateOrderAsync(
                    updatedOrder);

                // Refresh the shared collection after
                // the database update succeeds.

                await LoadOrdersAsync();
            }
            finally
            {
                IsUpdating = false;
            }
        }

        // ==========================================
        // DELETE EXISTING ORDER
        // ==========================================

        public async Task DeleteOrderAsync(
            string trackingNumber)
        {
            await _orderService.DeleteOrderAsync(
                trackingNumber);

            await LoadOrdersAsync();
        }

        // ==========================================
        // SAVE COMMAND VALIDATION
        // ==========================================

        private bool CanSave()
        {
            return !_isSaving

                && !IsUpdating

                && !_isLoadingServices

                && !string.IsNullOrWhiteSpace(
                    TrackingNumber)

                && string.IsNullOrEmpty(
                    CustomerNameService.GetValidationError(CustomerName))

                && !string.IsNullOrWhiteSpace(
                    ServiceCode)

                && AvailableServices.Any(service =>
                    string.Equals(service.ServiceCode, ServiceCode,
                        StringComparison.OrdinalIgnoreCase))

                && double.TryParse(
                    LoadInput, out double load)

                && load > 0

                && !double.IsNaN(load)

                && !double.IsInfinity(load)

                && int.TryParse(
                    QuantityIn, out int quantity)

                && quantity > 0

                && int.TryParse(
                    TurnaroundTime, out int hours)

                && hours > 0;
        }

        // ==========================================
        // PROPERTY CHANGE NOTIFICATION
        // ==========================================

        protected void OnPropertyChanged(
            [CallerMemberName]
            string? propertyName = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(
                    propertyName));
        }
    }

    // ==========================================
    // RELAY COMMAND
    // ==========================================

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        public RelayCommand(
            Action execute,
            Func<bool>? canExecute = null)
        {
            _execute = execute
                ?? throw new ArgumentNullException(
                    nameof(execute));

            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add =>
                CommandManager.RequerySuggested += value;

            remove =>
                CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter)
        {
            return _canExecute == null
                || _canExecute();
        }

        public void Execute(object? parameter)
        {
            _execute();
        }
    }
}