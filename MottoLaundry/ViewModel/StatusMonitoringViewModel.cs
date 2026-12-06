using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MottoLaundry.Models;
using MottoLaundry.Services;

namespace MottoLaundry.ViewModel
{
    /// <summary>
    /// Coordinates Status Monitoring data and operations.
    /// </summary>
    public class StatusMonitoringViewModel : INotifyPropertyChanged
    {
        private readonly StatusMonitoringService _service;

        private int _photoLoadVersion;

        public event PropertyChangedEventHandler? PropertyChanged;

        private void Notify(
            [CallerMemberName] string? property = null)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(property));
        }

        // =====================================================
        // SECTION 1: PROPERTIES
        // =====================================================

        public ObservableCollection<OrderModel> Orders { get; }

        public ObservableCollection<EmployeeModel> Employees { get; }
            = new ObservableCollection<EmployeeModel>();

        public async Task LoadEmployeesAsync()
        {
            EnsureNotBusy();
            IsBusy = true;
            try
            {
                var employees = await _service.GetActiveEmployeesAsync();
                Employees.Clear();
                foreach (var employee in employees)
                    Employees.Add(employee);
            }
            finally
            {
                IsBusy = false;
            }
        }

        public ObservableCollection<StorageModel> StorageLocations
        {
            get;
        } = new ObservableCollection<StorageModel>();

        // =====================================================
        // PHOTO COLLECTION
        // =====================================================

        public ObservableCollection<OrderPhotoModel> OrderPhotos
        {
            get;
        } = new ObservableCollection<OrderPhotoModel>();

        public bool HasPhotos =>
            OrderPhotos.Count > 0;

        public bool HasNoPhotos =>
            SelectedOrder != null &&
            !IsLoadingPhotos &&
            string.IsNullOrEmpty(PhotoLoadError) &&
            OrderPhotos.Count == 0;

        public int PhotoCount =>
            OrderPhotos.Count;

        // =====================================================
        // PHOTO LOADING STATE
        // =====================================================

        private bool _isLoadingPhotos;

        public bool IsLoadingPhotos
        {
            get => _isLoadingPhotos;
            private set
            {
                if (_isLoadingPhotos == value)
                    return;

                _isLoadingPhotos = value;

                Notify();
                Notify(nameof(HasNoPhotos));
            }
        }

        private string _photoLoadError = "";

        public string PhotoLoadError
        {
            get => _photoLoadError;
            private set
            {
                if (_photoLoadError == value)
                    return;

                _photoLoadError = value;

                Notify();
                Notify(nameof(HasPhotoLoadError));
                Notify(nameof(HasNoPhotos));
            }
        }

        public bool HasPhotoLoadError =>
            !string.IsNullOrWhiteSpace(PhotoLoadError);

        // =====================================================
        // SELECTED ORDER
        // =====================================================

        private OrderModel? _selectedOrder;

        public OrderModel? SelectedOrder
        {
            get => _selectedOrder;
            set
            {
                if (_selectedOrder == value)
                    return;

                // Unsubscribe from the previous order.

                if (_selectedOrder != null)
                {
                    _selectedOrder.PropertyChanged -=
                        SelectedOrder_PropertyChanged;
                }

                _selectedOrder = value;

                // Subscribe to the newly selected order.

                if (_selectedOrder != null)
                {
                    _selectedOrder.PropertyChanged +=
                        SelectedOrder_PropertyChanged;
                }

                Notify();

                NotifySelectedOrderProperties();

                // Automatically retrieve the selected
                // order's uploaded photos.

                _ = LoadOrderPhotosAsync();
            }
        }

        // =====================================================
        // DISPATCHED ORDER DISPLAY PROPERTIES
        // =====================================================

        public bool IsSelectedOrderDispatched =>
            SelectedOrder?.IsDispatched == true;

        public bool CanEditSelectedOrder =>
            SelectedOrder != null &&
            !SelectedOrder.IsDispatched &&
            !IsBusy;

        public bool ShowEditableNotes =>
            SelectedOrder != null &&
            !SelectedOrder.IsDispatched;

        public bool ShowReadOnlyNotes =>
            SelectedOrder?.IsDispatched == true;

        public string DisplayNotes
        {
            get
            {
                if (SelectedOrder == null)
                    return "No notes.";

                return string.IsNullOrWhiteSpace(
                    SelectedOrder.Notes)
                    ? "No notes."
                    : SelectedOrder.Notes;
            }
        }

        // =====================================================
        // OPERATION STATE
        // =====================================================

        private bool _isBusy;

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (_isBusy == value)
                    return;

                _isBusy = value;

                Notify();
                Notify(nameof(CanEditSelectedOrder));
            }
        }

        // =====================================================
        // SECTION 2: CONSTRUCTOR
        // =====================================================

        public StatusMonitoringViewModel(
            ObservableCollection<OrderModel> orders)
        {
            Orders = orders ??
                throw new ArgumentNullException(nameof(orders));

            _service = new StatusMonitoringService();

            // Automatically notify the View whenever
            // the photo collection changes.

            OrderPhotos.CollectionChanged +=
                (sender, args) =>
                {
                    Notify(nameof(HasPhotos));
                    Notify(nameof(HasNoPhotos));
                    Notify(nameof(PhotoCount));
                };
        }

        // =====================================================
        // SECTION 3: LOAD STORAGE LOCATIONS
        // =====================================================

        /// <summary>
        /// Retrieves active storage locations from SQL Server.
        /// </summary>
        public async Task LoadStorageLocationsAsync()
        {
            EnsureNotBusy();

            IsBusy = true;

            try
            {
                var locations =
                    await _service.GetActiveStorageLocationsAsync();

                StorageLocations.Clear();

                foreach (var location in locations)
                {
                    StorageLocations.Add(location);
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        // =====================================================
        // SECTION 4: UPDATE STATUS
        // =====================================================

        /// <summary>
        /// Validates and saves progress and storage details
        /// for the selected order.
        /// </summary>
        public async Task UpdateAsync(
            string[] statuses,
            string[] employees,
            string notes,
            int? quantityOut,
            int? bagQuantity,
            int? storageId)
        {
            EnsureNotBusy();

            OrderModel order = SelectedOrder ??
                throw new InvalidOperationException(
                    "Select an order first.");

            IsBusy = true;

            try
            {
                await _service.UpdateAsync(
                    order,
                    statuses,
                    employees,
                    notes,
                    quantityOut,
                    bagQuantity,
                    storageId);

                if (ReferenceEquals(SelectedOrder, order))
                {
                    NotifySelectedOrderProperties();
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        // =====================================================
        // SECTION 5: DISPATCH
        // =====================================================

        /// <summary>
        /// Dispatches the selected order in SQL Server.
        /// </summary>
        public async Task DispatchAsync()
        {
            EnsureNotBusy();

            OrderModel order = SelectedOrder ??
                throw new InvalidOperationException(
                    "Select an order first.");

            IsBusy = true;

            try
            {
                await _service.DispatchAsync(order);

                if (ReferenceEquals(SelectedOrder, order))
                {
                    // Update the View so that editable
                    // controls become read-only.

                    NotifySelectedOrderProperties();

                    // Previously uploaded photos remain
                    // accessible after dispatching.

                    await LoadOrderPhotosAsync();
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        // =====================================================
        // SECTION 6: PHOTO UPLOAD
        // =====================================================

        /// <summary>
        /// Saves the selected photo for the current order.
        /// </summary>
        public async Task UploadPhotoAsync(string filePath)
        {
            EnsureNotBusy();

            OrderModel order = SelectedOrder ??
                throw new InvalidOperationException(
                    "Select an order first.");

            IsBusy = true;

            try
            {
                await _service.UploadPhotoAsync(
                    order,
                    filePath);

                // Refresh the collection after a
                // successful upload.

                if (ReferenceEquals(SelectedOrder, order))
                {
                    await LoadOrderPhotosAsync();
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        // =====================================================
        // SECTION 7: RETRIEVE ORDER PHOTOS
        // NEW FUNCTIONALITY
        // =====================================================

        /// <summary>
        /// Retrieves all uploaded photos belonging to
        /// the currently selected order.
        ///
        /// Supports both active and dispatched orders.
        /// </summary>
        public async Task RemoveOrderPhotoAsync(OrderPhotoModel photo)
        {
            EnsureNotBusy();

            OrderModel order = SelectedOrder ??
                throw new InvalidOperationException("Select an order first.");

            if (!OrderPhotos.Contains(photo))
                throw new InvalidOperationException("Photo is not part of the selected order.");

            IsBusy = true;
            try
            {
                await _service.RemoveOrderPhotoAsync(order, photo.PhotoID);

                if (ReferenceEquals(SelectedOrder, order))
                    await LoadOrderPhotosAsync();
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task LoadOrderPhotosAsync()
        {
            // Assign a unique version to each retrieval.
            // This prevents an older database request
            // from replacing the photos of a newer selection.

            int loadVersion = ++_photoLoadVersion;

            OrderModel? order = SelectedOrder;

            IsLoadingPhotos = order != null;

            PhotoLoadError = "";

            // Remove photos belonging to the
            // previously selected order.

            OrderPhotos.Clear();

            if (order == null)
            {
                IsLoadingPhotos = false;

                NotifyPhotoProperties();

                return;
            }

            try
            {
                // Retrieve all photo records
                // from the Service layer.

                var photos =
                    await _service.GetOrderPhotosAsync(order);

                // Ignore the result if the selected
                // order has changed while loading.

                if (loadVersion != _photoLoadVersion ||
                    !ReferenceEquals(SelectedOrder, order))
                {
                    return;
                }

                foreach (var photo in photos)
                {
                    OrderPhotos.Add(photo);
                }
            }
            catch (Exception)
            {
                // Ignore errors belonging to an
                // outdated selection.

                if (loadVersion != _photoLoadVersion ||
                    !ReferenceEquals(SelectedOrder, order))
                {
                    return;
                }

                OrderPhotos.Clear();

                PhotoLoadError =
                    "Unable to retrieve order photos. " +
                    "Please try again.";
            }
            finally
            {
                // Only the latest request can change
                // the current photo loading state.

                if (loadVersion == _photoLoadVersion &&
                    ReferenceEquals(SelectedOrder, order))
                {
                    IsLoadingPhotos = false;

                    NotifyPhotoProperties();
                }
            }
        }

        // =====================================================
        // SECTION 8: SELECTED ORDER PROPERTY CHANGES
        // NEW FUNCTIONALITY
        // =====================================================

        /// <summary>
        /// Updates the View whenever the selected order's
        /// dispatch status or notes change.
        /// </summary>
        private void SelectedOrder_PropertyChanged(
            object? sender,
            PropertyChangedEventArgs e)
        {
            if (!ReferenceEquals(sender, SelectedOrder))
                return;

            if (string.IsNullOrEmpty(e.PropertyName) ||
                e.PropertyName == nameof(OrderModel.IsDispatched) ||
                e.PropertyName == nameof(OrderModel.Notes) ||
                e.PropertyName == nameof(OrderModel.ServiceStatus))
            {
                NotifySelectedOrderProperties();
            }
        }

        // =====================================================
        // SECTION 9: DISPLAY PROPERTY NOTIFICATIONS
        // =====================================================

        private void NotifySelectedOrderProperties()
        {
            Notify(nameof(IsSelectedOrderDispatched));
            Notify(nameof(CanEditSelectedOrder));
            Notify(nameof(ShowEditableNotes));
            Notify(nameof(ShowReadOnlyNotes));
            Notify(nameof(DisplayNotes));
            Notify(nameof(HasNoPhotos));
        }

        private void NotifyPhotoProperties()
        {
            Notify(nameof(HasPhotos));
            Notify(nameof(HasNoPhotos));
            Notify(nameof(PhotoCount));
            Notify(nameof(HasPhotoLoadError));
        }

        // =====================================================
        // SECTION 10: REFRESH
        // =====================================================

        /// <summary>
        /// Recalculates derived status information.
        /// </summary>
        public void RefreshOrder(OrderModel order)
        {
            _service.Refresh(order);

            if (ReferenceEquals(SelectedOrder, order))
            {
                NotifySelectedOrderProperties();
            }
        }

        // =====================================================
        // SECTION 11: OPERATION GUARD
        // =====================================================

        /// <summary>
        /// Prevents overlapping asynchronous write operations.
        /// </summary>
        private void EnsureNotBusy()
        {
            if (IsBusy)
            {
                throw new InvalidOperationException(
                    "Please wait for the current operation " +
                    "to finish.");
            }
        }
    }
}