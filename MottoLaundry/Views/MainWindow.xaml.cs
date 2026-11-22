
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
        // Shared ViewModel instance
        private readonly CustomerRecordViewModel _viewModel;

        // Authentication state
        private bool _isAuthenticated = false;

        public MainWindow()
        {
            InitializeComponent();

            // Create shared ViewModel only once
            _viewModel = new CustomerRecordViewModel();

            // Sidebar navigation
            Sidebar.NavigationRequested += OnNavigationRequested;

            // Update maximize button when window state changes
            StateChanged += MainWindow_StateChanged;

            // Show LoginView first
            OpenLogin();
        }

        // ==========================================
        // CUSTOM WINDOW CONTROLS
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
                    // Ignore if the mouse is no longer pressed
                }
            }
        }

        private void btnMinimize_Click(
            object sender,
            RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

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

        private void btnClose_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }

        // ==========================================
        // LOGIN AUTHENTICATION
        // ==========================================

        private void OpenLogin()
        {
            _isAuthenticated = false;

            // Hide sidebar
            Sidebar.Visibility = Visibility.Collapsed;

            // Login occupies entire application area
            Grid.SetColumn(MainContent, 0);
            Grid.SetColumnSpan(MainContent, 2);

            var loginView = new LogInView();

            loginView.LoginSucceeded += OnLoginSucceeded;

            MainContent.Content = loginView;
        }

        private void OnLoginSucceeded(
            object? sender,
            LoginSucceededEventArgs e)
        {
            _isAuthenticated = true;

            // Show sidebar after successful login
            Sidebar.Visibility = Visibility.Visible;

            // Restore normal content layout
            Grid.SetColumn(MainContent, 1);
            Grid.SetColumnSpan(MainContent, 1);

            OpenDashboard();
        }

        // ==========================================
        // SIDEBAR NAVIGATION
        // ==========================================

        private void OnNavigationRequested(string section)
        {
            if (!_isAuthenticated)
                return;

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
                    ChangeSection(new ReportView());
                    break;
            }
        }

        private void OpenDashboard()
        {
            if (!_isAuthenticated)
                return;

            var dashboardView =
                new DashboardView(_viewModel);

            ChangeSection(dashboardView);
        }

        private void OpenCustomerRecord()
        {
            if (!_isAuthenticated)
                return;

            var customerRecordView =
                new CustomerRecordView(_viewModel);

            // Add Order navigation
            customerRecordView.NavigateToAddOrderRequested +=
                (s, e) =>
                {
                    OpenAddOrder();
                };

            // Update Order navigation
            customerRecordView.NavigateToUpdateOrderRequested +=
                (s, order) =>
                {
                    OpenUpdateOrder(order);
                };

            ChangeSection(customerRecordView);
        }

        private void OpenAddOrder()
        {
            if (!_isAuthenticated)
                return;

            var addOrderView =
                new AddOrderView(_viewModel);

            ChangeSection(addOrderView);
        }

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

            var updateOrderView =
                new UpdateOrderView();

            // Load selected order information
            updateOrderView.LoadOrder(order);

            // Back / Cancel navigation
            updateOrderView.NavigateBackRequested +=
                (s, e) =>
                {
                    OpenCustomerRecord();
                };

            // Update order in database
            updateOrderView.OrderUpdateRequested +=
                async (s, e) =>
                {
                    try
                    {
                        await _viewModel.UpdateOrderAsync(
                            e.TrackingNumber,
                            e.CustomerName,
                            e.ServiceCode,
                            e.Load);

                        MessageBox.Show(
                            "Order updated successfully.",
                            "Update Order",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);

                        OpenCustomerRecord();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            $"Unable to update order:\n{ex.Message}",
                            "Update Order",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    }
                };

            ChangeSection(updateOrderView);
        }

        private void ChangeSection(UserControl section)
        {
            if (!_isAuthenticated)
                return;

            MainContent.Content = section;
        }
    }
}
