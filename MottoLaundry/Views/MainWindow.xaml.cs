using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MottoLaundry.Models;
using MottoLaundry.ViewModel;
using MottoLaundry.Views.Dashboard;
using MottoLaundry.Views.CustomerRecord;
using MottoLaundry.Views.StatusMonitoring;
using MottoLaundry.Views.Report;
using MottoLaundry.Views.LogIn;

namespace MottoLaundry.Views
{
    public partial class MainWindow : Window
    {
        // ==========================================
        // FIELDS
        // ==========================================

        private readonly CustomerRecordViewModel _viewModel;

        private bool _isAuthenticated = false;
        private bool _isUpdatingOrder = false;

        // ==========================================
        // CONSTRUCTOR
        // ==========================================

        public MainWindow()
        {
            InitializeComponent();

            _viewModel = new CustomerRecordViewModel();

            Sidebar.NavigationRequested +=
                OnNavigationRequested;

            StateChanged += MainWindow_StateChanged;

            OpenLogin();
        }

        // ==========================================
        // CUSTOM TITLE BAR
        // ==========================================

        private void TitleBar_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaximize();
                return;
            }

            if (e.LeftButton == MouseButtonState.Pressed)
            {
                try
                {
                    DragMove();
                }
                catch (InvalidOperationException)
                {
                }
            }
        }

        // ==========================================
        // MINIMIZE WINDOW
        // ==========================================

        private void btnMinimize_Click(
            object sender,
            RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        // ==========================================
        // MAXIMIZE WINDOW
        // ==========================================

        private void btnMaximize_Click(
            object sender,
            RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void ToggleMaximize()
        {
            WindowState =
                WindowState == WindowState.Maximized
                    ? WindowState.Normal
                    : WindowState.Maximized;
        }

        private void MainWindow_StateChanged(
            object? sender,
            EventArgs e)
        {
            btnMaximize.Content =
                WindowState == WindowState.Maximized
                    ? "❐"
                    : "□";
        }

        // ==========================================
        // CLOSE WINDOW
        // ==========================================

        private void btnClose_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isUpdatingOrder)
            {
                MessageBox.Show(
                    "Please wait until the order update is finished.",
                    "Update in Progress",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            Close();
        }

        // ==========================================
        // LOGIN
        // ==========================================

        private void OpenLogin()
        {
            _isAuthenticated = false;

            Sidebar.Visibility = Visibility.Collapsed;

            Grid.SetColumn(MainContent, 0);

            Grid.SetColumnSpan(MainContent, 2);

            var loginView = new LogInView();

            loginView.LoginSucceeded +=
                OnLoginSucceeded;

            MainContent.Content = loginView;
        }

        // ==========================================
        // LOGIN SUCCESS
        // ==========================================

        private void OnLoginSucceeded(
            object? sender,
            LoginSucceededEventArgs e)
        {
            _isAuthenticated = true;

            Sidebar.Visibility = Visibility.Visible;

            Grid.SetColumn(MainContent, 1);

            Grid.SetColumnSpan(MainContent, 1);

            OpenDashboard();
        }

        // ==========================================
        // SIDEBAR NAVIGATION
        // ==========================================

        private void OnNavigationRequested(
            string section)
        {
            if (!_isAuthenticated)
                return;

            if (_isUpdatingOrder)
            {
                MessageBox.Show(
                    "Please wait until the order update is finished.",
                    "Update in Progress",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            switch (section)
            {
                case "Dashboard":

                    OpenDashboard();

                    break;

                case "CustomerRecord":

                    OpenCustomerRecord();

                    break;

                case "StatusMonitoring":

                    ChangeSection(
                        new StatusMonitoringView(_viewModel));

                    break;

                case "Report":

                    ChangeSection(
                        new ReportView());

                    break;
            }
        }

        // ==========================================
        // OPEN DASHBOARD
        // ==========================================

        private void OpenDashboard()
        {
            if (!_isAuthenticated)
                return;

            var dashboardView =
                new DashboardView(_viewModel);

            ChangeSection(dashboardView);
        }

        // ==========================================
        // OPEN CUSTOMER RECORD
        // ==========================================

        private void OpenCustomerRecord()
        {
            if (!_isAuthenticated)
                return;

            var customerRecordView =
                new CustomerRecordView(_viewModel);

            // Navigate to Add Order.

            customerRecordView
                .NavigateToAddOrderRequested += (s, e) =>
                {
                    OpenAddOrder();
                };

            // Navigate to Update Order.

            customerRecordView
                .NavigateToUpdateOrderRequested += (s, order) =>
                {
                    OpenUpdateOrder(order);
                };

            ChangeSection(customerRecordView);
        }

        // ==========================================
        // OPEN ADD ORDER
        // ==========================================

        private void OpenAddOrder()
        {
            if (!_isAuthenticated)
                return;

            var addOrderView =
                new AddOrderView(_viewModel);

            ChangeSection(addOrderView);
        }

        // ==========================================
        // OPEN UPDATE ORDER
        // ==========================================

        private void OpenUpdateOrder(OrderModel order)
        {
            if (!_isAuthenticated)
                return;

            if (order == null)
            {
                MessageBox.Show(
                    "Please select an order to update.",
                    "Update Order",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            // ======================================
            // CREATE UPDATE ORDER VIEW
            // ======================================

            var updateOrderView =
                new UpdateOrderView();

            // Load the selected order information.

            updateOrderView.LoadOrder(order);

            // ======================================
            // BACK AND CANCEL NAVIGATION
            // ======================================

            updateOrderView
                .NavigateBackRequested += (s, e) =>
                {
                    OpenCustomerRecord();
                };

            // ======================================
            // HANDLE UPDATE REQUEST
            // ======================================

            updateOrderView
                .OrderUpdateRequested += async (s, e) =>
                {
                    if (_isUpdatingOrder)
                        return;

                    _isUpdatingOrder = true;

                    updateOrderView.SetSaving(true);

                    try
                    {
                        // ==================================
                        // PASS UPDATED MODEL TO VIEWMODEL
                        // ==================================

                        await _viewModel.UpdateOrderAsync(
                            e.Order);

                        // ==================================
                        // MARK ORDER AS SAVED
                        // ==================================

                        updateOrderView.MarkAsSaved();

                        // ==================================
                        // SUCCESS MESSAGE
                        // ==================================

                        MessageBox.Show(
                            "Order updated successfully.\n\n" +
                            $"Tracking Number: {e.Order.TrackingNumber}",
                            "Update Order",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);

                        // ==================================
                        // RETURN TO CUSTOMER RECORD
                        // ==================================

                        OpenCustomerRecord();
                    }
                    catch (Exception ex)
                    {
                        // Remain on the Update Order View
                        // so the user can correct the input.

                        MessageBox.Show(
                            $"Unable to update order:\n{ex.Message}",
                            "Update Order",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    }
                    finally
                    {
                        // Restore controls regardless
                        // of success or failure.

                        _isUpdatingOrder = false;

                        updateOrderView.SetSaving(false);
                    }
                };

            // ======================================
            // DISPLAY UPDATE ORDER VIEW
            // ======================================

            ChangeSection(updateOrderView);
        }

        // ==========================================
        // CHANGE CURRENT SECTION
        // ==========================================

        private void ChangeSection(UserControl section)
        {
            if (!_isAuthenticated)
                return;

            MainContent.Content = section;
        }
    }
}