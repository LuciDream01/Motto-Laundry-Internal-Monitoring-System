using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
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

        private HwndSource? _windowSource;

        // ==========================================
        // WINDOWS API CONSTANTS
        // ==========================================

        private const int WM_GETMINMAXINFO = 0x0024;

        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;

        // ==========================================
        // WINDOWS API STRUCTURES
        // ==========================================

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        // ==========================================
        // WINDOWS API METHODS
        // ==========================================

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(
            IntPtr hwnd,
            uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(
            IntPtr hMonitor,
            ref MONITORINFO lpmi);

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
        // INITIALIZE WINDOW MESSAGE HOOK
        // ==========================================

        protected override void OnSourceInitialized(
            EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr windowHandle =
                new WindowInteropHelper(this).Handle;

            _windowSource =
                HwndSource.FromHwnd(windowHandle);

            _windowSource?.AddHook(WindowProc);
        }

        // ==========================================
        // REMOVE WINDOW MESSAGE HOOK
        // ==========================================

        protected override void OnClosed(EventArgs e)
        {
            _windowSource?.RemoveHook(WindowProc);

            _windowSource = null;

            base.OnClosed(e);
        }

        // ==========================================
        // HANDLE WINDOWS MESSAGES
        // ==========================================

        private IntPtr WindowProc(
            IntPtr hwnd,
            int msg,
            IntPtr wParam,
            IntPtr lParam,
            ref bool handled)
        {
            switch (msg)
            {
                case WM_GETMINMAXINFO:

                    handled = ApplyMonitorWorkingArea(
                        hwnd,
                        lParam);

                    break;
            }

            return IntPtr.Zero;
        }

        // ==========================================
        // FIX MAXIMIZED WINDOW SIZE
        // ==========================================

        private bool ApplyMonitorWorkingArea(
            IntPtr hwnd,
            IntPtr lParam)
        {
            if (lParam == IntPtr.Zero)
                return false;

            IntPtr monitorHandle = MonitorFromWindow(
                hwnd,
                MONITOR_DEFAULTTONEAREST);

            if (monitorHandle == IntPtr.Zero)
                return false;

            MONITORINFO monitorInfo = new MONITORINFO
            {
                cbSize = Marshal.SizeOf<MONITORINFO>()
            };

            if (!GetMonitorInfo(
                    monitorHandle,
                    ref monitorInfo))
            {
                return false;
            }

            MINMAXINFO minMaxInfo =
                Marshal.PtrToStructure<MINMAXINFO>(lParam);

            // Full monitor dimensions.
            RECT monitorArea = monitorInfo.rcMonitor;

            // Available monitor dimensions,
            // excluding the Windows taskbar.
            RECT workingArea = monitorInfo.rcWork;

            // Set the maximized window position.
            minMaxInfo.ptMaxPosition.X =
                workingArea.Left - monitorArea.Left;

            minMaxInfo.ptMaxPosition.Y =
                workingArea.Top - monitorArea.Top;

            // Set the maximized window dimensions.
            minMaxInfo.ptMaxSize.X =
                workingArea.Right - workingArea.Left;

            minMaxInfo.ptMaxSize.Y =
                workingArea.Bottom - workingArea.Top;

            // Preserve minimum window dimensions
            // while accounting for display scaling.
            var compositionTarget =
                _windowSource?.CompositionTarget;

            double dpiScaleX =
                compositionTarget?.TransformToDevice.M11 ?? 1.0;

            double dpiScaleY =
                compositionTarget?.TransformToDevice.M22 ?? 1.0;

            minMaxInfo.ptMinTrackSize.X = Math.Max(
                minMaxInfo.ptMinTrackSize.X,
                (int)Math.Ceiling(MinWidth * dpiScaleX));

            minMaxInfo.ptMinTrackSize.Y = Math.Max(
                minMaxInfo.ptMinTrackSize.Y,
                (int)Math.Ceiling(MinHeight * dpiScaleY));

            // Apply the corrected dimensions.
            Marshal.StructureToPtr(
                minMaxInfo,
                lParam,
                false);

            return true;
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

            dashboardView.NavigateToStatusMonitoringRequested += (s, e) =>
            {
                OnNavigationRequested("StatusMonitoring");
            };

            dashboardView.NavigateToReportsRequested += (s, e) =>
            {
                if (!_isAuthenticated || _isUpdatingOrder)
                    return;

                var reportView = new ReportView();
                reportView.RequestOrderIssuesNavigation();
                ChangeSection(reportView);
            };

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

            customerRecordView.NavigateToOrderDetailsRequested += (s, order) =>
            {
                var detailsView = new CustomerOrderDetailsView(order);
                detailsView.NavigateBackRequested += (sender, args) =>
                {
                    ChangeSection(customerRecordView);
                };
                ChangeSection(detailsView);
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

            // Navigate back to Customer Records.

            addOrderView
                .NavigateBackRequested += (s, e) =>
                {
                    OpenCustomerRecord();
                };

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