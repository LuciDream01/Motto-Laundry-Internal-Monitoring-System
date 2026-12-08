using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using MottoLaundry.Models;
using MottoLaundry.Services;
using MottoLaundry.ViewModel;

namespace MottoLaundry.Views.StatusMonitoring
{
    public partial class StatusMonitoringView : UserControl
    {
        // =====================================================
        // FIELDS
        // =====================================================

        private readonly CustomerRecordViewModel _customerViewModel;
        private readonly StatusMonitoringViewModel _statusViewModel;
        private readonly StatusMonitoringService _statusService;
        private readonly ICollectionView _ordersView;

        private readonly HashSet<OrderModel> _subscribedOrders =
            new HashSet<OrderModel>();

        private OrderModel? _selectedOrder;
        private string _selectedStatus = "Active";

        private bool _loading;
        private bool _closingDetails;
        private bool _refreshingGrid;
        private bool _refreshPending;
        private bool _suppressOrderNotifications;
        private bool _operationInProgress;

        private bool _storageLocationsLoaded;
        private bool _employeesLoaded;
        private bool _subscriptionsAttached;

        // =====================================================
        // SECTION 1: INITIALIZATION
        // =====================================================

        public StatusMonitoringView(
            CustomerRecordViewModel viewModel)
        {
            InitializeComponent();

            _customerViewModel = viewModel ??
                throw new ArgumentNullException(nameof(viewModel));

            _statusViewModel = new StatusMonitoringViewModel(
                _customerViewModel.Orders);

            _statusService = new StatusMonitoringService();

            DataContext = _statusViewModel;

            txtCurrentDate.Text =
                DateTime.Now.ToString("MMMM dd, yyyy");

            _suppressOrderNotifications = true;

            try
            {
                foreach (OrderModel order in _statusViewModel.Orders)
                {
                    _statusViewModel.RefreshOrder(order);
                }
            }
            finally
            {
                _suppressOrderNotifications = false;
            }

            // Independent collection view.
            // Dashboard and Status Monitoring must not
            // share the same filtering state.

            _ordersView = new ListCollectionView(
                _statusViewModel.Orders);

            _ordersView.Filter = FilterOrder;

            dgOrders.ItemsSource = _ordersView;

            AttachSubscriptions();

            txtNotes.TextChanged += (s, e) => RefreshTimelineVisuals();

            Loaded += StatusMonitoringView_Loaded;
            Unloaded += StatusMonitoringView_Unloaded;

            UpdateCounts();
            UpdateSelectedCardAppearance();
        }

        // =====================================================
        // SECTION 2: LOAD STORAGE LOCATIONS
        // =====================================================

        private async void StatusMonitoringView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            AttachSubscriptions();

            if (_selectedOrder != null &&
                _statusViewModel.SelectedOrder != _selectedOrder)
            {
                _statusViewModel.SelectedOrder = _selectedOrder;
            }

            UpdateCounts();
            ScheduleGridRefresh();

            if ((_storageLocationsLoaded && _employeesLoaded) ||
                _operationInProgress)
            {
                return;
            }

            SetOperationState(true);

            try
            {
                if (!_employeesLoaded)
                {
                    try
                    {
                        await _statusViewModel.LoadEmployeesAsync();
                        _employeesLoaded = true;
                        if (_selectedOrder != null)
                            LoadEmployeeSelections();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            "Unable to load employees.\n\n" + ex.Message,
                            "Employee Loading Failed",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    }
                }

                if (!_storageLocationsLoaded)
                    await _statusViewModel.LoadStorageLocationsAsync();

                _storageLocationsLoaded = true;

                if (_selectedOrder != null)
                {
                    LoadSelectedStorageLocation();
                }
            }
            catch (Exception ex)
            {
                _storageLocationsLoaded = false;

                MessageBox.Show(
                    "Unable to load storage locations.\n\n" +
                    ex.Message,
                    "Storage Loading Failed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            finally
            {
                SetOperationState(false);
            }
        }

        // =====================================================
        // SECTION 3: FILTER ORDERS
        // =====================================================

        private static bool IsActiveOrder(OrderModel order)
        {
            return !order.IsDispatched &&
                !string.Equals(order.ServiceStatus?.Trim(),
                    "Dispatched", StringComparison.OrdinalIgnoreCase);
        }

        private bool FilterOrder(object item)
        {
            if (item is not OrderModel order)
                return false;

            bool matchesStatus =
                _selectedStatus == "All" ||
                (_selectedStatus == "Active"
                    ? IsActiveOrder(order)
                    : string.Equals(
                        order.ServiceStatus?.Trim(),
                        _selectedStatus.Trim(),
                        StringComparison.OrdinalIgnoreCase));

            string search =
                txtSearch?.Text?.Trim() ?? "";

            // An exact service code takes priority over partial text matches.
            if (!string.IsNullOrWhiteSpace(search) &&
                _statusViewModel.Orders.Any(item => string.Equals(
                    item.ServiceCode?.Trim(), search,
                    StringComparison.OrdinalIgnoreCase)))
            {
                return matchesStatus && string.Equals(
                    order.ServiceCode?.Trim(), search,
                    StringComparison.OrdinalIgnoreCase);
            }

            bool matchesSearch =
                string.IsNullOrWhiteSpace(search) ||

                (order.CustomerName ?? "").Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase) ||

                (order.TrackingNumber ?? "").Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase) ||

                string.Equals(
                    order.ServiceCode?.Trim(),
                    search,
                    StringComparison.OrdinalIgnoreCase);

            return matchesStatus && matchesSearch;
        }

        // =====================================================
        // SECTION 4: STATUS CARD CLICK
        // =====================================================

        private void StatusCard_Click(
            object sender,
            MouseButtonEventArgs e)
        {
            if (_operationInProgress)
                return;

            if (sender is not Border card)
                return;

            string status =
                card.Tag?.ToString()?.Trim() ?? "Active";

            // Clicking an already selected status
            // clears the selection and displays all orders.

            _selectedStatus =
                string.Equals(_selectedStatus, status,
                    StringComparison.OrdinalIgnoreCase)
                    ? "All"
                    : status;

            UpdateSelectedCardAppearance();

            RefreshGrid();
        }

        // =====================================================
        // SECTION 5: CARD HIGHLIGHT
        // =====================================================

        private void UpdateSelectedCardAppearance()
        {
            Border[] cards =
            {
                cardIntake,
                cardNotStarted,
                cardInProgress,
                cardCompleted,
                cardUnclaimed,
                cardDispatched
            };

            foreach (Border card in cards)
            {
                bool selected = string.Equals(
                    card.Tag?.ToString()?.Trim(),
                    _selectedStatus,
                    StringComparison.OrdinalIgnoreCase);

                card.BorderBrush = selected
                    ? new SolidColorBrush(
                        Color.FromRgb(8, 6, 94))
                    : Brushes.Transparent;

                card.BorderThickness = selected
                    ? new Thickness(2)
                    : new Thickness(0);
            }
        }

        // =====================================================
        // SECTION 6: PROPERTY SUBSCRIPTIONS
        // =====================================================

        private void AttachSubscriptions()
        {
            if (_subscriptionsAttached)
                return;

            _statusViewModel.Orders.CollectionChanged +=
                Orders_CollectionChanged;

            foreach (OrderModel order in _statusViewModel.Orders)
            {
                SubscribeOrder(order);
            }

            _subscriptionsAttached = true;
        }

        private void SubscribeOrder(OrderModel order)
        {
            if (order == null)
                return;

            if (_subscribedOrders.Add(order))
            {
                order.PropertyChanged += Order_PropertyChanged;
            }
        }

        private void UnsubscribeOrder(OrderModel order)
        {
            if (order == null)
                return;

            if (_subscribedOrders.Remove(order))
            {
                order.PropertyChanged -= Order_PropertyChanged;
            }
        }

        // =====================================================
        // SECTION 7: COLLECTION CHANGES
        // =====================================================

        private void Orders_CollectionChanged(
            object? sender,
            NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null)
            {
                foreach (OrderModel order in e.OldItems)
                {
                    UnsubscribeOrder(order);
                }
            }

            if (e.NewItems != null)
            {
                foreach (OrderModel order in e.NewItems)
                {
                    SubscribeOrder(order);
                }
            }

            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                foreach (OrderModel oldOrder in
                    _subscribedOrders.ToArray())
                {
                    UnsubscribeOrder(oldOrder);
                }

                foreach (OrderModel order in
                    _statusViewModel.Orders)
                {
                    SubscribeOrder(order);
                }
            }

            UpdateCounts();
            ScheduleGridRefresh();
        }

        // =====================================================
        // SECTION 8: PROPERTY CHANGES
        // =====================================================

        private void Order_PropertyChanged(
            object? sender,
            PropertyChangedEventArgs e)
        {
            if (_suppressOrderNotifications)
                return;

            string? property = e.PropertyName;

            if (string.IsNullOrEmpty(property) ||
                property == nameof(OrderModel.ServiceStatus) ||
                property == nameof(OrderModel.IsDispatched))
            {
                UpdateCounts();
                ScheduleGridRefresh();
            }
            else if (
                property == nameof(OrderModel.CustomerName) ||
                property == nameof(OrderModel.TrackingNumber) ||
                property == nameof(OrderModel.ServiceCode))
            {
                ScheduleGridRefresh();
            }
        }

        // =====================================================
        // SECTION 9: COALESCED GRID REFRESH
        // =====================================================

        private void ScheduleGridRefresh()
        {
            if (_refreshPending)
                return;

            _refreshPending = true;

            Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    _refreshPending = false;

                    if (!IsLoaded)
                        return;

                    if (_operationInProgress)
                        return;

                    RefreshGrid();
                }),
                DispatcherPriority.Background);
        }

        private void RefreshGrid()
        {
            if (_ordersView == null ||
                _refreshingGrid ||
                _operationInProgress)
            {
                return;
            }

            _refreshingGrid = true;

            try
            {
                _ordersView.Refresh();
            }
            finally
            {
                _refreshingGrid = false;
            }

            // Close details if the selected order no longer
            // belongs to the active filter or collection.

            if (_selectedOrder != null &&
                (!FilterOrder(_selectedOrder) ||
                 !_statusViewModel.Orders.Contains(_selectedOrder)))
            {
                CloseDetailsPanel();
            }
        }

        // =====================================================
        // SECTION 10: SELECT ORDER
        // =====================================================

        private void dgOrders_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (_closingDetails ||
                _refreshingGrid ||
                _operationInProgress)
            {
                return;
            }

            OrderModel? selected =
                dgOrders.SelectedItem as OrderModel;

            if (selected == null)
            {
                if (_selectedOrder != null)
                {
                    CloseDetailsPanel();
                }

                return;
            }

            _selectedOrder = selected;

            // Assigning the selected order automatically
            // retrieves its photos through the ViewModel.

            _statusViewModel.SelectedOrder = selected;

            OrdersColumn.Width =
                new GridLength(1, GridUnitType.Star);

            DetailsGapColumn.Width =
                new GridLength(10);

            DetailsColumn.Width =
                new GridLength(400);

            UpdateStatusPanel.Visibility =
                Visibility.Visible;

            LoadSelectedOrderDetails();
        }

        // =====================================================
        // SECTION 11: LOAD SELECTED ORDER DETAILS
        // =====================================================

        private void LoadSelectedOrderDetails()
        {
            if (_selectedOrder == null)
                return;

            _loading = true;
            _suppressOrderNotifications = true;

            try
            {
                _statusViewModel.RefreshOrder(_selectedOrder);

                // CUSTOMER INFORMATION

                txtSelectedTracking.Text =
                    _selectedOrder.TrackingNumber;

                txtSelectedCustomer.Text =
                    _selectedOrder.CustomerName;

                txtSelectedService.Text =
                    _selectedOrder.ServiceCode;

                txtSelectedLoad.Text =
                    $"{_selectedOrder.Load:0.##} kg";

                txtSelectedQuantityIn.Text =
                    $"{_selectedOrder.QuantityIn} pcs";

                // STATUS INFORMATION

                txtServiceStatus.Text =
                    _selectedOrder.ServiceStatus;

                txtScheduleStatus.Text =
                    _selectedOrder.ScheduleStatus;

                UpdateScheduleStatusColor();

                // NOTES
                // The ViewModel controls whether the editable
                // TextBox or read-only notes box is visible.

                txtNotes.Text =
                    _selectedOrder.Notes ?? "";

                // PROGRESS STAGES

                SetComboBoxSelectedValue(
                    cmbWashing,
                    _selectedOrder.Washing.Status);

                SetComboBoxSelectedValue(
                    cmbDrying,
                    _selectedOrder.Drying.Status);

                SetComboBoxSelectedValue(
                    cmbFolding,
                    _selectedOrder.Folding.Status);

                SetComboBoxSelectedValue(
                    cmbPacking,
                    _selectedOrder.Packing.Status);

                // EMPLOYEE NAMES

                LoadEmployeeSelections();

                // QUANTITY OUT

                txtQuantityOut.Text =
                    _selectedOrder.QuantityOut?.ToString() ?? "";

                // QUANTITY OF BAGS

                txtBagQuantity.Text =
                    _selectedOrder.BagQuantity?.ToString() ?? "";

                // STORAGE LOCATION

                LoadSelectedStorageLocation();
            }
            finally
            {
                _suppressOrderNotifications = false;
                _loading = false;
            }

            RefreshStageStates();
            RefreshStorageStates();
            RefreshActionStates();
        }

        // =====================================================
        // SECTION 12: LOAD SAVED STORAGE LOCATION
        // =====================================================

        private void LoadSelectedStorageLocation()
        {
            if (_selectedOrder == null)
                return;

            // Restore the normal active storage list.

            cmbStorageLocation.ItemsSource =
                _statusViewModel.StorageLocations;

            cmbStorageLocation.SelectedIndex = -1;

            cmbStorageLocation.ToolTip =
                "Select the assigned storage location.";

            if (!_selectedOrder.StorageID.HasValue)
                return;

            int storageId =
                _selectedOrder.StorageID.Value;

            StorageModel? selectedStorage =
                _statusViewModel.StorageLocations
                    .FirstOrDefault(
                        storage => storage.StorageID == storageId);

            if (selectedStorage != null)
            {
                cmbStorageLocation.SelectedValue = storageId;

                return;
            }

            // Previously assigned storage might no longer
            // be active. Preserve its historical display
            // for dispatched orders only.

            if (_selectedOrder.IsDispatched)
            {
                var historicalLocations =
                    _statusViewModel.StorageLocations.ToList();

                string historicalCode =
                    _selectedOrder.StorageCode ?? "";

                historicalLocations.Add(
                    new StorageModel
                    {
                        StorageID = storageId,

                        StorageCode = historicalCode,

                        StorageName =
                            string.IsNullOrWhiteSpace(historicalCode)
                                ? $"Storage #{storageId} (Unavailable)"
                                : $"{historicalCode} (Unavailable)"
                    });

                cmbStorageLocation.ItemsSource =
                    historicalLocations;

                cmbStorageLocation.SelectedValue =
                    storageId;
            }
            else
            {
                cmbStorageLocation.ToolTip =
                    "The previously assigned storage location " +
                    "is unavailable. Select an active location.";
            }
        }

        // =====================================================
        // SECTION 13: COMBOBOX HELPERS
        // =====================================================

        private void LoadEmployeeSelections()
        {
            if (_selectedOrder == null)
                return;

            LoadEmployeeSelection(cmbWashingEmployee, _selectedOrder.Washing.EmployeeNameOrId);
            LoadEmployeeSelection(cmbDryingEmployee, _selectedOrder.Drying.EmployeeNameOrId);
            LoadEmployeeSelection(cmbFoldingEmployee, _selectedOrder.Folding.EmployeeNameOrId);
            LoadEmployeeSelection(cmbPackingEmployee, _selectedOrder.Packing.EmployeeNameOrId);
        }

        private void LoadEmployeeSelection(ComboBox box, string? savedName)
        {
            string name = savedName?.Trim() ?? "";
            var choices = new List<EmployeeModel>
            {
                new EmployeeModel { DisplayName = "Select Employee" }
            };
            choices.AddRange(_statusViewModel.Employees);

            // Preserve the saved name even if the employee is no longer active.
            var selected = choices.FirstOrDefault(employee =>
                string.Equals(employee.EmployeeName, name, StringComparison.OrdinalIgnoreCase));

            if (selected == null)
            {
                selected = new EmployeeModel
                {
                    EmployeeName = name,
                    DisplayName = name + " (Unavailable)"
                };
                choices.Add(selected);
            }

            box.ItemsSource = choices;
            box.SelectedItem = selected;
        }

        private static string GetEmployeeName(ComboBox box)
        {
            return (box.SelectedItem as EmployeeModel)?.EmployeeName ?? "";
        }

        private static void SetComboBoxSelectedValue(
            ComboBox comboBox,
            string value)
        {
            foreach (ComboBoxItem item in comboBox.Items)
            {
                if (item.Content?.ToString() == value)
                {
                    comboBox.SelectedItem = item;

                    return;
                }
            }

            comboBox.SelectedIndex = 0;
        }

        private static string GetComboBoxValue(
            ComboBox comboBox)
        {
            return (comboBox.SelectedItem as ComboBoxItem)?
                .Content?.ToString() ?? "Not Started";
        }

        private string[] GetSelectedStatuses()
        {
            return new[]
            {
                GetComboBoxValue(cmbWashing),
                GetComboBoxValue(cmbDrying),
                GetComboBoxValue(cmbFolding),
                GetComboBoxValue(cmbPacking)
            };
        }

        // =====================================================
        // SECTION 14: STAGE CHANGE
        // =====================================================

        private void StageCombo_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (_loading ||
                _selectedOrder == null ||
                _operationInProgress)
            {
                return;
            }

            RefreshStageStates();

            RefreshStorageStates();

            UpdateServiceStatusPreview();

            RefreshActionStates();
        }

        // =====================================================
        // SECTION 15: SERVICE STATUS PREVIEW
        // =====================================================

        private void UpdateServiceStatusPreview()
        {
            if (_selectedOrder == null)
                return;

            if (_selectedOrder.IsDispatched)
            {
                txtServiceStatus.Text = "Dispatched";

                return;
            }

            txtServiceStatus.Text =
                _statusService.CalculateServiceStatus(
                    GetSelectedStatuses());
        }

        // =====================================================
        // SECTION 16: SCHEDULE STATUS COLOR
        // =====================================================

        private void UpdateScheduleStatusColor()
        {
            if (txtScheduleStatus.Text == "Delayed")
            {
                txtScheduleStatus.Foreground =
                    new SolidColorBrush(
                        Color.FromRgb(197, 41, 54));
            }
            else
            {
                txtScheduleStatus.Foreground =
                    new SolidColorBrush(
                        Color.FromRgb(35, 157, 87));
            }
        }

        // =====================================================
        // SECTION 17: STAGE STATES
        // =====================================================

        private void RefreshStageStates()
        {
            if (_selectedOrder == null)
                return;

            ComboBox[] boxes =
            {
                cmbWashing,
                cmbDrying,
                cmbFolding,
                cmbPacking
            };

            CheckBox[] checks =
            {
                chkWashing,
                chkDrying,
                chkFolding,
                chkPacking
            };

            ComboBox[] employees =
            {
                cmbWashingEmployee,
                cmbDryingEmployee,
                cmbFoldingEmployee,
                cmbPackingEmployee
            };

            bool editable =
                !_selectedOrder.IsDispatched &&
                !_operationInProgress;

            for (int i = 0; i < 4; i++)
            {
                string previousStatus =
                    i == 0
                        ? "Completed"
                        : GetComboBoxValue(boxes[i - 1]);

                string currentStatus =
                    GetComboBoxValue(boxes[i]);

                bool unlocked =
                    editable &&
                    (i == 0 || previousStatus == "Completed");

                // Allow an invalid later-stage selection
                // to be corrected if an earlier stage
                // was changed back.

                bool canCorrect =
                    editable &&
                    currentStatus != "Not Started";

                boxes[i].IsEnabled =
                    unlocked || canCorrect;

                checks[i].IsChecked =
                    currentStatus == "Completed";

                employees[i].IsEnabled = _employeesLoaded && editable;

                ApplyStageColor(
                    boxes[i],
                    currentStatus);
            }

            txtNotes.IsReadOnly = !editable;

            RefreshTimelineVisuals();
        }

        // =====================================================
        // UI REFINEMENT: TIMELINE AND QUANTITY CONTROLS
        // =====================================================

        private void StageSegment_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not ComboBox combo ||
                !combo.IsEnabled || _operationInProgress)
                return;

            SetComboBoxSelectedValue(combo, button.Content?.ToString() ?? "Not Started");
        }

        private void QuantityStep_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not TextBox field ||
                !field.IsEnabled || _operationInProgress)
                return;

            int minimum = ReferenceEquals(field, txtBagQuantity) ? 1 : 0;
            if (!int.TryParse(field.Text, out int current))
            {
                if (!string.IsNullOrWhiteSpace(field.Text))
                    return;
                current = minimum;
                field.Text = current.ToString();
                return;
            }

            long next = (long)current + (button.Content?.ToString() == "+" ? 1 : -1);
            field.Text = Math.Max(minimum, Math.Min(int.MaxValue, next)).ToString();
        }

        private void RefreshTimelineVisuals()
        {
            if (_selectedOrder == null)
                return;

            string[] statuses = GetSelectedStatuses();
            Border[] bars = { barWashing, barDrying, barFolding, barPacking };
            Border[] circles = { circleWashing, circleDrying, circleFolding, circlePacking };
            Border[] badges = { badgeWashing, badgeDrying, badgeFolding, badgePacking };
            TextBlock[] markers = { markerWashing, markerDrying, markerFolding, markerPacking };
            TextBlock[] labels = { labelWashing, labelDrying, labelFolding, labelPacking };
            int completed = 0;

            for (int i = 0; i < statuses.Length; i++)
            {
                bool done = statuses[i] == "Completed";
                bool current = statuses[i] == "Current";
                bool locked = i > 0 && statuses[i - 1] != "Completed" && statuses[i] == "Not Started";
                if (done) completed++;
                bars[i].Background = done ? Brushes.MediumSeaGreen : current ? Brushes.Orange : new SolidColorBrush(Color.FromRgb(87, 84, 140));
                circles[i].Background = done ? Brushes.SeaGreen : current ? Brushes.DarkOrange : new SolidColorBrush(Color.FromRgb(240, 241, 252));
                markers[i].Text = done ? "✓" : locked ? "🔒" : (i + 1).ToString();
                markers[i].Foreground = done || current ? Brushes.White : new SolidColorBrush(Color.FromRgb(8, 6, 94));
                labels[i].Text = locked ? "Locked" : statuses[i];
                badges[i].Background = done ? new SolidColorBrush(Color.FromRgb(220, 244, 230)) : current ? new SolidColorBrush(Color.FromRgb(255, 232, 205)) : new SolidColorBrush(Color.FromRgb(240, 241, 252));
            }

            txtStageProgress.Text = $"{completed} of 4 stages done" + (completed == 4 ? " · Ready for storage checks" : "");
            complaintBadge.Visibility = string.IsNullOrWhiteSpace(txtNotes.Text) ? Visibility.Collapsed : Visibility.Visible;
        }

        // =====================================================
        // SECTION 18: PROGRESS STAGE COLORS
        // =====================================================

        private static void ApplyStageColor(
            ComboBox comboBox,
            string status)
        {
            switch (status)
            {
                // GREEN: COMPLETED

                case "Completed":

                    comboBox.Background =
                        new SolidColorBrush(
                            Color.FromRgb(187, 247, 208));

                    comboBox.Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(22, 101, 52));

                    break;

                // ORANGE: CURRENT

                case "Current":

                    comboBox.Background =
                        new SolidColorBrush(
                            Color.FromRgb(254, 215, 170));

                    comboBox.Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(154, 52, 18));

                    break;

                // RED: NOT STARTED

                default:

                    comboBox.Background =
                        new SolidColorBrush(
                            Color.FromRgb(252, 165, 165));

                    comboBox.Foreground =
                        new SolidColorBrush(
                            Color.FromRgb(153, 27, 27));

                    break;
            }
        }

        // =====================================================
        // SECTION 19: STORAGE FIELD STATES
        // =====================================================

        private void RefreshStorageStates()
        {
            if (_selectedOrder == null)
            {
                txtQuantityOut.IsEnabled = false;
                txtBagQuantity.IsEnabled = false;
                cmbStorageLocation.IsEnabled = false;

                return;
            }

            bool editable =
                !_selectedOrder.IsDispatched &&
                !_operationInProgress;

            string[] statuses =
                GetSelectedStatuses();

            string packingStatus =
                statuses[3];

            bool previousStagesCompleted =
                statuses[0] == "Completed" &&
                statuses[1] == "Completed" &&
                statuses[2] == "Completed";

            // QUANTITY OUT AND BAG QUANTITY

            bool canEditQuantities =
                editable &&
                previousStagesCompleted &&
                (packingStatus == "Current" ||
                 packingStatus == "Completed");

            txtQuantityOut.IsEnabled =
                canEditQuantities;

            txtBagQuantity.IsEnabled =
                canEditQuantities;

            // STORAGE LOCATION

            bool canEditStorage =
                editable &&
                previousStagesCompleted &&
                packingStatus == "Completed" &&
                _storageLocationsLoaded;

            cmbStorageLocation.IsEnabled =
                canEditStorage;

            // STORAGE HELPER TEXT

            if (_selectedOrder.IsDispatched)
            {
                txtStorageHelper.Text =
                    "This order has already been dispatched. " +
                    "Storage details cannot be modified.";

                return;
            }

            if (!_storageLocationsLoaded)
            {
                txtStorageHelper.Text =
                    "Storage locations are not loaded. " +
                    "Reopen Status Monitoring to retry.";

                return;
            }

            if (!previousStagesCompleted ||
                packingStatus == "Not Started")
            {
                txtStorageHelper.Text =
                    "Quantity Out and Quantity of Bags become " +
                    "available when Packing starts.";

                return;
            }

            if (packingStatus == "Current")
            {
                txtStorageHelper.Text =
                    "Enter Quantity Out and Quantity of Bags. " +
                    "Complete Packing to assign a storage location.";

                return;
            }

            if (packingStatus == "Completed")
            {
                txtStorageHelper.Text =
                    "Enter Quantity Out, Quantity of Bags " +
                    "and select a Storage Location before saving.";
            }
        }

        // =====================================================
        // SECTION 20: READ QUANTITY INPUT
        // =====================================================

        private static int? ReadOptionalQuantity(
            TextBox textBox,
            string fieldName,
            bool mustBePositive)
        {
            string input =
                textBox.Text?.Trim() ?? "";

            // Empty values remain NULL in SQL Server.

            if (string.IsNullOrWhiteSpace(input))
                return null;

            if (!int.TryParse(input, out int quantity))
            {
                throw new ArgumentException(
                    $"{fieldName} must be a valid whole number.");
            }

            if (mustBePositive && quantity <= 0)
            {
                throw new ArgumentException(
                    $"{fieldName} must be greater than zero.");
            }

            if (!mustBePositive && quantity < 0)
            {
                throw new ArgumentException(
                    $"{fieldName} cannot be negative.");
            }

            return quantity;
        }

        // =====================================================
        // SECTION 21: READ SELECTED STORAGE ID
        // =====================================================

        private int? GetSelectedStorageID()
        {
            if (cmbStorageLocation.SelectedValue is int storageId)
            {
                return storageId;
            }

            return null;
        }

        // =====================================================
        // SECTION 22: READ STORAGE DETAILS
        // =====================================================

        private void ReadStorageDetails(
            string packingStatus,
            out int? quantityOut,
            out int? bagQuantity,
            out int? storageId)
        {
            quantityOut = null;
            bagQuantity = null;
            storageId = null;

            OrderModel order = _selectedOrder ??
                throw new InvalidOperationException(
                    "Select an order first.");

            // PACKING NOT STARTED

            if (packingStatus == "Not Started")
            {
                // Do not silently delete previously saved
                // storage information.

                if (order.QuantityOut.HasValue ||
                    order.BagQuantity.HasValue ||
                    order.StorageID.HasValue)
                {
                    MessageBoxResult confirmation =
                        MessageBox.Show(
                            "Returning Packing to Not Started " +
                            "will clear the saved storage details.\n\n" +
                            "Do you want to continue?",
                            "Clear Storage Details",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Warning);

                    if (confirmation != MessageBoxResult.Yes)
                    {
                        throw new OperationCanceledException();
                    }
                }

                return;
            }

            // PACKING CURRENT OR COMPLETED

            quantityOut =
                ReadOptionalQuantity(
                    txtQuantityOut,
                    "Quantity Out",
                    false);

            bagQuantity =
                ReadOptionalQuantity(
                    txtBagQuantity,
                    "Quantity of Bags",
                    true);

            // PACKING CURRENT

            if (packingStatus == "Current")
            {
                if (order.StorageID.HasValue)
                {
                    MessageBoxResult confirmation =
                        MessageBox.Show(
                            "Returning Packing to Current " +
                            "will remove the assigned storage location.\n\n" +
                            "Do you want to continue?",
                            "Remove Storage Location",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Warning);

                    if (confirmation != MessageBoxResult.Yes)
                    {
                        throw new OperationCanceledException();
                    }
                }

                return;
            }

            // PACKING COMPLETED

            if (packingStatus == "Completed")
            {
                if (!_storageLocationsLoaded)
                {
                    throw new InvalidOperationException(
                        "Storage locations could not be loaded. " +
                        "Reopen Status Monitoring and try again.");
                }

                storageId =
                    GetSelectedStorageID();
            }
        }

        // =====================================================
        // SECTION 23: CHECK SAVED DISPATCH REQUIREMENTS
        // =====================================================

        private bool CanDispatchSelectedOrder()
        {
            if (_selectedOrder == null ||
                _selectedOrder.IsDispatched)
            {
                return false;
            }

            bool allStagesCompleted =
                _selectedOrder.Washing.IsCompleted &&
                _selectedOrder.Drying.IsCompleted &&
                _selectedOrder.Folding.IsCompleted &&
                _selectedOrder.Packing.IsCompleted;

            bool hasQuantityOut =
                _selectedOrder.QuantityOut.HasValue &&
                _selectedOrder.QuantityOut.Value >= 0;

            bool hasBagQuantity =
                _selectedOrder.BagQuantity.HasValue &&
                _selectedOrder.BagQuantity.Value > 0;

            bool hasStorage =
                _selectedOrder.StorageID.HasValue;

            return allStagesCompleted &&
                   hasQuantityOut &&
                   hasBagQuantity &&
                   hasStorage;
        }

        // =====================================================
        // SECTION 24: CHECK UNSAVED CHANGES
        // =====================================================

        private bool HasUnsavedChanges()
        {
            if (_selectedOrder == null ||
                _selectedOrder.IsDispatched)
            {
                return false;
            }

            string[] selectedStatuses =
                GetSelectedStatuses();

            string[] savedStatuses =
            {
                _selectedOrder.Washing.Status,
                _selectedOrder.Drying.Status,
                _selectedOrder.Folding.Status,
                _selectedOrder.Packing.Status
            };

            if (!selectedStatuses.SequenceEqual(savedStatuses))
                return true;

            string[] selectedEmployees =
            {
                GetEmployeeName(cmbWashingEmployee).Trim(),
                GetEmployeeName(cmbDryingEmployee).Trim(),
                GetEmployeeName(cmbFoldingEmployee).Trim(),
                GetEmployeeName(cmbPackingEmployee).Trim()
            };

            string[] savedEmployees =
            {
                _selectedOrder.Washing.EmployeeNameOrId?.Trim() ?? "",
                _selectedOrder.Drying.EmployeeNameOrId?.Trim() ?? "",
                _selectedOrder.Folding.EmployeeNameOrId?.Trim() ?? "",
                _selectedOrder.Packing.EmployeeNameOrId?.Trim() ?? ""
            };

            if (!selectedEmployees.SequenceEqual(savedEmployees))
                return true;

            if (txtNotes.Text != (_selectedOrder.Notes ?? ""))
                return true;

            if (txtQuantityOut.Text.Trim() !=
                (_selectedOrder.QuantityOut?.ToString() ?? ""))
            {
                return true;
            }

            if (txtBagQuantity.Text.Trim() !=
                (_selectedOrder.BagQuantity?.ToString() ?? ""))
            {
                return true;
            }

            if (GetSelectedStorageID() !=
                _selectedOrder.StorageID)
            {
                return true;
            }

            return false;
        }

        // =====================================================
        // SECTION 25: ACTION BUTTON STATES
        // =====================================================

        private void RefreshActionStates()
        {
            bool editable =
                _selectedOrder != null &&
                !_selectedOrder.IsDispatched &&
                !_operationInProgress;

            btnUpdateStatus.IsEnabled =
                editable && _employeesLoaded;

            btnUploadPhoto.IsEnabled =
                editable;

            btnDispatchOrder.IsEnabled =
                editable &&
                CanDispatchSelectedOrder();

            // Button visibility is handled by the
            // IsSelectedOrderDispatched XAML bindings.
            //
            // Photo thumbnails remain available
            // regardless of dispatch status.
        }

        // =====================================================
        // SECTION 26: OPERATION PROTECTION
        // =====================================================

        private void SetOperationState(bool isBusy)
        {
            _operationInProgress = isBusy;

            // Prevent changing orders while an
            // asynchronous database operation is running.

            dgOrders.IsEnabled = !isBusy;

            txtSearch.IsEnabled = !isBusy;

            cardIntake.IsEnabled = !isBusy;
            cardNotStarted.IsEnabled = !isBusy;
            cardInProgress.IsEnabled = !isBusy;
            cardCompleted.IsEnabled = !isBusy;
            cardUnclaimed.IsEnabled = !isBusy;
            cardDispatched.IsEnabled = !isBusy;

            RefreshStageStates();
            RefreshStorageStates();
            RefreshActionStates();

            if (!isBusy)
            {
                ScheduleGridRefresh();
            }
        }

        // =====================================================
        // SECTION 27: UPDATE STATUS
        // =====================================================

        private async void btnUpdateStatus_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_selectedOrder == null ||
                _selectedOrder.IsDispatched ||
                _operationInProgress)
            {
                return;
            }

            OrderModel orderBeingUpdated =
                _selectedOrder;

            string[] statuses =
                GetSelectedStatuses();

            string[] employees =
            {
                GetEmployeeName(cmbWashingEmployee),
                GetEmployeeName(cmbDryingEmployee),
                GetEmployeeName(cmbFoldingEmployee),
                GetEmployeeName(cmbPackingEmployee)
            };

            string notes =
                txtNotes.Text;

            SetOperationState(true);

            try
            {
                // STEP 1: RETRIEVE STORAGE INPUT

                ReadStorageDetails(
                    statuses[3],
                    out int? quantityOut,
                    out int? bagQuantity,
                    out int? storageId);

                // STEP 2: PASS VALUES TO VIEWMODEL

                await _statusViewModel.UpdateAsync(
                    statuses,
                    employees,
                    notes,
                    quantityOut,
                    bagQuantity,
                    storageId);

                // STEP 3: RELOAD SAVED VALUES

                if (_selectedOrder == orderBeingUpdated)
                {
                    LoadSelectedOrderDetails();
                }

                // STEP 4: UPDATE STATUS COUNTS

                UpdateCounts();

                MessageBox.Show(
                    "Order status and storage details " +
                    "saved to database successfully!",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (OperationCanceledException)
            {
                // User cancelled the storage changes.
                // No database update was performed.
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Update Failed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            finally
            {
                SetOperationState(false);
            }
        }

        // =====================================================
        // SECTION 28: DISPATCH ORDER
        // =====================================================

        private async void btnDispatchOrder_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_selectedOrder == null ||
                _selectedOrder.IsDispatched ||
                _operationInProgress)
            {
                return;
            }

            // STEP 1: CHECK UNSAVED CHANGES

            if (HasUnsavedChanges())
            {
                MessageBox.Show(
                    "You have unsaved changes.\n\n" +
                    "Click Update Status before dispatching.",
                    "Unsaved Changes",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            // STEP 2: CHECK SAVED REQUIREMENTS

            if (!CanDispatchSelectedOrder())
            {
                MessageBox.Show(
                    "Complete and save all progress stages " +
                    "and storage details before dispatching.",
                    "Cannot Dispatch",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            // STEP 3: CONFIRM DISPATCH

            MessageBoxResult confirmation =
                MessageBox.Show(
                    $"Dispatch order {_selectedOrder.TrackingNumber}?\n\n" +
                    "The order will become read-only after dispatching.\n\n" +
                    "Saved photos and notes will remain available " +
                    "for viewing.",
                    "Confirm Dispatch",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

            if (confirmation != MessageBoxResult.Yes)
                return;

            OrderModel orderBeingDispatched =
                _selectedOrder;

            SetOperationState(true);

            try
            {
                // STEP 4: DISPATCH THROUGH VIEWMODEL

                await _statusViewModel.DispatchAsync();

                // STEP 5: RELOAD ORDER
                //
                // ViewModel notifications automatically:
                // - Hide editable notes.
                // - Display saved notes.
                // - Hide modification buttons.
                // - Retain the photo collection.

                if (_selectedOrder == orderBeingDispatched)
                {
                    LoadSelectedOrderDetails();
                }

                UpdateCounts();

                MessageBox.Show(
                    "Order dispatched successfully!",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Cannot Dispatch",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            finally
            {
                SetOperationState(false);
            }
        }

        // =====================================================
        // SECTION 29: UPLOAD PHOTO
        // =====================================================

        private async void RemovePhoto_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOrder == null || _selectedOrder.IsDispatched ||
                _operationInProgress || sender is not Button button ||
                button.Tag is not OrderPhotoModel photo ||
                !_statusViewModel.OrderPhotos.Contains(photo))
                return;

            if (MessageBox.Show("Remove this photo from the order?", "Remove Photo",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            SetOperationState(true);
            try
            {
                await _statusViewModel.RemoveOrderPhotoAsync(photo);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Remove Photo Failed",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                SetOperationState(false);
            }
        }

        private async void btnUploadPhoto_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_selectedOrder == null ||
                _selectedOrder.IsDispatched ||
                _operationInProgress)
            {
                return;
            }

            OpenFileDialog dialog =
                new OpenFileDialog
                {
                    Title = "Select Order Photo",

                    Filter =
                        "Image Files|*.jpg;*.jpeg;*.png;*.bmp",

                    CheckFileExists = true,

                    Multiselect = false
                };

            if (dialog.ShowDialog() != true)
                return;

            SetOperationState(true);

            try
            {
                // UploadPhotoAsync automatically refreshes
                // the ViewModel's OrderPhotos collection.

                await _statusViewModel.UploadPhotoAsync(
                    dialog.FileName);

                MessageBox.Show(
                    "Photo saved successfully!",
                    "Success",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Upload Failed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            finally
            {
                SetOperationState(false);
            }
        }

        // =====================================================
        // SECTION 30: CLOSE DETAILS
        // =====================================================

        private void btnCloseDetails_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_operationInProgress)
                return;

            if (_selectedOrder != null &&
                !_selectedOrder.IsDispatched &&
                HasUnsavedChanges())
            {
                MessageBoxResult confirmation =
                    MessageBox.Show(
                        "You have unsaved changes.\n\n" +
                        "Close without saving?",
                        "Unsaved Changes",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                if (confirmation != MessageBoxResult.Yes)
                    return;
            }

            CloseDetailsPanel();
        }

        private void CloseDetailsPanel()
        {
            if (_closingDetails ||
                _operationInProgress)
            {
                return;
            }

            _closingDetails = true;

            try
            {
                UpdateStatusPanel.Visibility =
                    Visibility.Collapsed;

                DetailsGapColumn.Width =
                    new GridLength(0);

                DetailsColumn.Width =
                    new GridLength(0);

                OrdersColumn.Width =
                    new GridLength(1, GridUnitType.Star);

                _selectedOrder = null;

                // Clearing the selected order also clears
                // its photo collection and notes bindings.

                _statusViewModel.SelectedOrder = null;

                dgOrders.SelectedItem = null;

                txtQuantityOut.Clear();

                txtBagQuantity.Clear();

                txtNotes.Clear();

                cmbStorageLocation.ItemsSource =
                    _statusViewModel.StorageLocations;

                cmbStorageLocation.SelectedIndex = -1;

                RefreshStorageStates();
                RefreshActionStates();
            }
            finally
            {
                _closingDetails = false;
            }
        }

        // =====================================================
        // SECTION 31: SEARCH
        // =====================================================

        private void txtSearch_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            ScheduleGridRefresh();
        }

        // =====================================================
        // SECTION 32: UPDATE STATUS COUNTS
        // =====================================================

        private void UpdateCounts()
        {
            if (_statusViewModel == null)
                return;

            var orders =
                _statusViewModel.Orders;

            int active = 0;
            int queued = 0;
            int inProgress = 0;
            int completed = 0;
            int inStorage = 0;
            int dispatched = 0;

            foreach (OrderModel order in orders)
            {
                if (IsActiveOrder(order))
                    active++;

                string status =
                    order.ServiceStatus?.Trim() ?? "";

                switch (status)
                {
                    case "Queued":
                        queued++;
                        break;

                    case "In Progress":
                        inProgress++;
                        break;

                    case "Completed":
                        completed++;
                        break;

                    case "In Storage":
                        inStorage++;
                        break;

                    case "Dispatched":
                        dispatched++;
                        break;
                }
            }

            txtIntakeCount.Text =
                active.ToString();

            txtNotStartedCount.Text =
                queued.ToString();

            txtInProgressCount.Text =
                inProgress.ToString();

            txtCompletedCount.Text =
                completed.ToString();

            txtUnclaimedCount.Text =
                inStorage.ToString();

            txtDispatchedCount.Text =
                dispatched.ToString();
        }

        // =====================================================
        // SECTION 33: CLEANUP
        // =====================================================

        private void StatusMonitoringView_Unloaded(
            object sender,
            RoutedEventArgs e)
        {
            if (_subscriptionsAttached)
            {
                _statusViewModel.Orders.CollectionChanged -=
                    Orders_CollectionChanged;

                foreach (OrderModel order in
                    _subscribedOrders.ToArray())
                {
                    UnsubscribeOrder(order);
                }

                _subscriptionsAttached = false;
            }

            // Unsubscribe the ViewModel from the selected
            // order and invalidate pending photo requests.

            _statusViewModel.SelectedOrder = null;
        }

        // =====================================================
        // SECTION 34: SAFE IMAGE LOADING
        // NEW FUNCTIONALITY
        // =====================================================

        /// <summary>
        /// Loads an image from a saved file path.
        /// OnLoad allows the file stream to close immediately.
        /// </summary>
        private static BitmapImage LoadPhotoImage(
            string photoPath,
            int decodePixelWidth = 0)
        {
            if (string.IsNullOrWhiteSpace(photoPath))
            {
                throw new ArgumentException(
                    "The photo path is empty.");
            }

            if (!File.Exists(photoPath))
            {
                throw new FileNotFoundException(
                    "The saved photo could not be found " +
                    "or accessed.",
                    photoPath);
            }

            using var stream = new FileStream(
                photoPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);

            BitmapImage bitmap = new BitmapImage();

            bitmap.BeginInit();

            bitmap.CacheOption =
                BitmapCacheOption.OnLoad;

            bitmap.StreamSource =
                stream;

            // Decode smaller images for thumbnails.
            // This reduces memory consumption.

            if (decodePixelWidth > 0)
            {
                bitmap.DecodePixelWidth =
                    decodePixelWidth;
            }

            bitmap.EndInit();

            if (bitmap.CanFreeze)
            {
                bitmap.Freeze();
            }

            return bitmap;
        }

        // =====================================================
        // SECTION 35: LOAD PHOTO THUMBNAIL
        // NEW FUNCTIONALITY
        // =====================================================

        private void PhotoThumbnail_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Image image)
                return;

            LoadPhotoThumbnail(image);
        }

        // =====================================================
        // SECTION 36: PHOTO DATACONTEXT CHANGED
        // NEW FUNCTIONALITY
        // =====================================================

        private void PhotoThumbnail_DataContextChanged(
            object sender,
            DependencyPropertyChangedEventArgs e)
        {
            if (sender is not Image image)
                return;

            // Prevent displaying the previous photo
            // when a thumbnail is reused.

            image.Source = null;

            if (!image.IsLoaded)
                return;

            LoadPhotoThumbnail(image);
        }

        // =====================================================
        // SECTION 37: THUMBNAIL DISPLAY
        // NEW FUNCTIONALITY
        // =====================================================

        private void LoadPhotoThumbnail(Image image)
        {
            image.Source = null;

            image.ToolTip = null;

            if (image.DataContext is not OrderPhotoModel photo)
                return;

            try
            {
                // Load a smaller decoded image rather than
                // the full-resolution original.

                image.Source =
                    LoadPhotoImage(
                        photo.PhotoPath,
                        180);

                image.ToolTip =
                    $"Uploaded: {photo.UploadedAt:MMMM dd, yyyy hh:mm tt}";
            }
            catch (Exception)
            {
                // Keep the thumbnail empty.
                // The XAML fallback placeholder becomes visible.

                image.Source = null;

                image.ToolTip =
                    "This photo is missing, inaccessible, " +
                    "or could not be opened.";
            }
        }

        // =====================================================
        // SECTION 38: OPEN ENLARGED PHOTO
        // NEW FUNCTIONALITY
        // =====================================================

        private void PhotoThumbnail_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_operationInProgress)
                return;

            if (_selectedOrder == null)
                return;

            if (sender is not Button button)
                return;

            if (button.Tag is not OrderPhotoModel photo)
                return;

            // Verify that the photo belongs to the
            // currently displayed photo collection.

            if (!_statusViewModel.OrderPhotos.Contains(photo))
                return;

            try
            {
                // Load the original image without reducing
                // its resolution.

                BitmapImage fullImage =
                    LoadPhotoImage(photo.PhotoPath);

                // Open the dedicated photo preview window.
                // This window will be created in Phase 8 and 9.

                PhotoPreviewWindow preview =
                    new PhotoPreviewWindow(
                        fullImage,
                        _selectedOrder.TrackingNumber,
                        photo.UploadedAt);

                Window? owner =
                    Window.GetWindow(this);

                if (owner != null)
                {
                    preview.Owner = owner;
                }

                preview.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to open the selected photo.\n\n" +
                    "The image may have been moved, deleted, " +
                    "corrupted, or stored on another computer.\n\n" +
                    ex.Message,
                    "Photo Unavailable",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        // =====================================================
        // SECTION 39: RETRY PHOTO RETRIEVAL
        // NEW FUNCTIONALITY
        // =====================================================

        private async void btnRetryPhotos_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_selectedOrder == null ||
                _operationInProgress ||
                _statusViewModel.IsLoadingPhotos)
            {
                return;
            }

            // The ViewModel handles database retrieval errors
            // and protects against outdated photo results.

            await _statusViewModel.LoadOrderPhotosAsync();
        }
    }
}