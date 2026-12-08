using System;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.Tasks;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using MottoLaundry.Models;
using MottoLaundry.Repository;
using MottoLaundry.Services;
using MottoLaundry.ViewModel;

namespace MottoLaundry.Views.Report
{
    /// <summary>
    /// Interaction logic for ReportView.xaml
    /// </summary>
    public partial class ReportView : UserControl
    {
        // =====================================================
        // SECTION 1: VIEWMODEL
        // =====================================================

        private readonly ReportViewModel _viewModel;
        private bool _ordersReadyForExport;
        private bool _teamReadyForExport;
        private bool _navigateToOrderIssues;

        public void RequestOrderIssuesNavigation()
        {
            _navigateToOrderIssues = true;
        }

        // =====================================================
        // SECTION 2: CONSTRUCTOR
        // =====================================================

        public ReportView()
        {
            InitializeComponent();

            // Initialize the architectural dependencies.

            IOrderRepository repository =
                App.Services.GetRequiredService<IOrderRepository>();

            ReportService reportService =
                new ReportService(repository);

            _viewModel =
                new ReportViewModel(reportService, new ReportPeriodService(repository));

            DataContext = _viewModel;

            ReportDatePicker.DisplayDateStart = new DateTime(1900, 1, 1);
            ReportDatePicker.DisplayDateEnd = DateTime.Today;
            ReportDatePicker.SelectedDate = _viewModel.ReportDate;
            ReportDatePicker.SelectedDateChanged += ReportDatePicker_SelectedDateChanged;


            // Display the default Order Issues UserControl.

            ShowOrderIssues();

            // Display the Team Performance UserControl.

            ShowTeamPerformance();

            // Both period charts are bound directly in ReportView.xaml.

            // Load records when ReportView is opened.

            Loaded += ReportView_Loaded;
        }

        // =====================================================
        // SECTION 3: REPORT VIEW LOADED
        // =====================================================

        private async void ReportView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            // Retrieve order records and employee performance.
            //
            // Order Status Distribution is automatically
            // calculated when order records are retrieved.

            await LoadOrdersAsync();
            await LoadEmployeePerformanceAsync();

            if (_navigateToOrderIssues && IsLoaded)
            {
                _navigateToOrderIssues = false;
                OrderIssuesContent.BringIntoView();
            }
        }

        // =====================================================
        // SECTION 4: RETRIEVE ORDERS
        // =====================================================

        private async Task LoadOrdersAsync()
        {
            if (_viewModel.IsLoading ||
                _viewModel.IsResolving)
            {
                return;
            }

            try
            {
                // Retrieve records through the ViewModel.

                _ordersReadyForExport = false;
                await _viewModel.LoadOrdersAsync();
                _ordersReadyForExport = true;

                // The ViewModel automatically updates:
                //
                // 1. OrderIssues
                // 2. ResolvedOrderIssues
                // 3. OrderStatusDistribution
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to retrieve order records.\n\n" +
                    ex.Message,
                    "Report Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // =====================================================
        // SECTION 5: SHOW ORDER ISSUES
        // =====================================================

        private void ShowOrderIssues()
        {
            if (_viewModel.IsResolving)
                return;

            // Clear the previously selected order.

            _viewModel.ClearSelectedOrder();

            var issueView =
                new OrderIssueView();

            // Connect the unresolved order collection.

            issueView.LoadOrders(
                _viewModel.OrderIssues);

            // Navigate to resolved order issues.

            issueView.ResolvedIssuesRequested +=
                ShowResolvedOrderIssues;

            // Open resolution view when an order
            // is directly selected from the DataGrid.

            issueView.ResolveOrderRequested +=
                ShowResolveOrderIssue;

            // Replace the current UserControl.

            OrderIssuesContent.Content = issueView;
        }

        // =====================================================
        // SECTION 6: SHOW RESOLVED ORDER ISSUES
        // =====================================================

        private void ShowResolvedOrderIssues()
        {
            if (_viewModel.IsResolving)
                return;

            _viewModel.ClearSelectedOrder();

            var resolvedView =
                new ResolvedOrderIssueView();

            // Connect the resolved order collection.

            resolvedView.LoadOrders(
                _viewModel.ResolvedOrderIssues);

            // Return to unresolved order issues.

            resolvedView.OrderIssuesRequested +=
                ShowOrderIssues;

            // Replace the current UserControl.

            OrderIssuesContent.Content = resolvedView;
        }

        // =====================================================
        // SECTION 7: SHOW ORDER RESOLUTION
        // =====================================================

        private void ShowResolveOrderIssue(
            OrderModel order)
        {
            if (order == null ||
                _viewModel.IsLoading ||
                _viewModel.IsResolving)
            {
                return;
            }

            if (order.IssueStatus != "Issue")
                return;

            // Store the selected order in the ViewModel.

            _viewModel.SelectOrderIssue(order);

            // Pass the selected order to the UserControl.

            var resolveView =
                new ResolveOrderIssueView(order);

            // Return without modifying the order.

            resolveView.BackRequested +=
                ShowOrderIssues;

            // Handle the Resolve button.

            resolveView.ResolveRequested +=
                ResolveOrderIssue;

            // Replace the current UserControl.

            OrderIssuesContent.Content = resolveView;
        }

        // =====================================================
        // SECTION 8: RESOLVE ORDER ISSUE
        // =====================================================

        private async void ResolveOrderIssue(
            OrderModel order)
        {
            if (order == null ||
                _viewModel.IsLoading ||
                _viewModel.IsResolving)
            {
                return;
            }

            if (order.IssueStatus != "Issue")
                return;

            var resolveView =
                OrderIssuesContent.Content
                    as ResolveOrderIssueView;

            try
            {
                // Temporarily disable the UserControl
                // to prevent repeated clicks.

                if (resolveView != null)
                {
                    resolveView.IsEnabled = false;
                }

                // Ensure the correct order is selected.

                _viewModel.SelectOrderIssue(order);

                // Execute the database resolution
                // through the ViewModel.

                bool resolved =
                    await _viewModel
                        .ResolveSelectedOrderAsync();

                // Handle unsuccessful resolution.

                if (!resolved)
                {
                    MessageBox.Show(
                        "The order issue could not be resolved. " +
                        "The record may have already been " +
                        "resolved or modified.",
                        "Resolution Unsuccessful",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    // Retrieve the latest database records.

                    await LoadOrdersAsync();

                    ShowOrderIssues();

                    return;
                }

                // The ViewModel has already refreshed:
                //
                // 1. OrderIssues
                // 2. ResolvedOrderIssues
                // 3. OrderStatusDistribution

                // Return to unresolved order issues.

                ShowOrderIssues();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to resolve the order issue.\n\n" +
                    ex.Message,
                    "Resolution Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                // Restore interaction after the operation.

                if (resolveView != null)
                {
                    resolveView.IsEnabled = true;
                }
            }
        }

        // =====================================================
        // SECTION 9: SHOW TEAM PERFORMANCE
        // =====================================================

        private void ShowTeamPerformance()
        {
            // Initialize the Team Performance UserControl
            // using the existing ReportViewModel.

            var teamPerformanceView =
                new TeamPerformanceView(_viewModel);

            // Ensure the UserControl occupies the
            // available space inside the ContentControl.

            TeamPerformanceContent.HorizontalContentAlignment =
                HorizontalAlignment.Stretch;

            TeamPerformanceContent.VerticalContentAlignment =
                VerticalAlignment.Stretch;

            // Display the Team Performance UserControl.

            TeamPerformanceContent.Content =
                teamPerformanceView;
        }

        // =====================================================
        // SECTION 10: LOAD TEAM PERFORMANCE
        // =====================================================

        private async Task LoadEmployeePerformanceAsync()
        {
            // Prevent duplicate retrieval requests.

            if (_viewModel.IsLoadingEmployeePerformance)
                return;

            try
            {
                // Retrieve employee performance
                // through the ViewModel.

                _teamReadyForExport = false;
                await _viewModel
                    .LoadEmployeePerformanceAsync();
                _teamReadyForExport = true;

                // The EmployeePerformance ObservableCollection
                // automatically updates the bound DataGrid.
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to retrieve employee performance.\n\n" +
                    ex.Message,
                    "Team Performance Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // =====================================================
        // SECTION 11: SHOW ORDER STATUS DISTRIBUTION
        // =====================================================

        private void ShowOrderStatusDistribution()
        {
            // Initialize the Order Status Distribution
            // UserControl using the existing ReportViewModel.

            var distributionView =
                new OrderStatusDistributionView(_viewModel);

            // Ensure the UserControl occupies the
            // available space inside the ContentControl.

            OrderStatusChartContent.HorizontalContentAlignment =
                HorizontalAlignment.Stretch;

            OrderStatusChartContent.VerticalContentAlignment =
                VerticalAlignment.Stretch;

            // Display the Order Status Distribution UserControl.

            OrderStatusChartContent.Content =
                distributionView;
        }
        // Refresh all report sections for the selected period.
        private async void ReportingPeriod_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.IsLoading || _viewModel.IsResolving ||
                _viewModel.IsLoadingEmployeePerformance)
                return;

            if (sender is Button button && button.Tag is string period)
            {
                // A complaint detail may belong to the previous period.
                // Keep the list view (open or resolved) when possible.
                if (OrderIssuesContent.Content is ResolveOrderIssueView)
                    ShowOrderIssues();

                _viewModel.SetReportingPeriod(period);
                await LoadEmployeePerformanceAsync();
            }
        }

        // Select any historical day, week or month using the calendar.
        private async void ReportDatePicker_SelectedDateChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (_viewModel.IsLoading || _viewModel.IsResolving ||
                _viewModel.IsLoadingEmployeePerformance ||
                !ReportDatePicker.SelectedDate.HasValue)
            {
                ReportDatePicker.SelectedDateChanged -= ReportDatePicker_SelectedDateChanged;
                ReportDatePicker.SelectedDate = _viewModel.ReportDate;
                ReportDatePicker.SelectedDateChanged += ReportDatePicker_SelectedDateChanged;
                return;
            }

            DateTime date = ReportDatePicker.SelectedDate.Value.Date;
            if (date == _viewModel.ReportDate)
                return;

            if (OrderIssuesContent.Content is ResolveOrderIssueView)
                ShowOrderIssues();

            _viewModel.SetReportingPeriod(_viewModel.ReportingPeriod, date);
            await LoadEmployeePerformanceAsync();
        }

        // Scroll to the order record without leaving Reports.
        private void OrderRecord_Click(object sender, RoutedEventArgs e)
        {
            OrderRecordSection.BringIntoView();
        }

        // =====================================================
        // REPORT EXPORTS
        // =====================================================

        private void ExportReportPdf_Click(object sender, RoutedEventArgs e) =>
            ExportReport("performance-report", "pdf", true, true,
                path => ReportExportService.ExportPerformancePdf(path, _viewModel));

        private void ExportTeamPdf_Click(object sender, RoutedEventArgs e) =>
            ExportReport("team-performance", "pdf", false, true,
                path => ReportExportService.ExportTeamPdf(path, _viewModel));

        private void ExportTeamCsv_Click(object sender, RoutedEventArgs e) =>
            ExportReport("team-performance", "csv", false, true,
                path => ReportExportService.ExportTeamCsv(path, _viewModel));

        private void ExportOrderPdf_Click(object sender, RoutedEventArgs e) =>
            ExportReport("order-record", "pdf", true, false,
                path => ReportExportService.ExportOrdersPdf(path, _viewModel));

        private void ExportOrderCsv_Click(object sender, RoutedEventArgs e) =>
            ExportReport("order-record", "csv", true, false,
                path => ReportExportService.ExportOrdersCsv(path, _viewModel));

        private void ExportReport(string name, string extension, bool needsOrders,
            bool needsTeam, Action<string> export)
        {
            if (_viewModel.IsLoading || _viewModel.IsResolving ||
                _viewModel.IsLoadingEmployeePerformance ||
                (needsOrders && !_ordersReadyForExport) ||
                (needsTeam && !_teamReadyForExport))
            {
                MessageBox.Show("Report data is not ready. If loading failed, reopen Reports and try again.",
                    "Export unavailable", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "Export report",
                FileName = $"motto_{name}_{_viewModel.ExportPeriodStart:yyyy-MM-dd}_to_{_viewModel.ExportPeriodEndInclusive:yyyy-MM-dd}.{extension}",
                Filter = extension == "pdf" ? "PDF document (*.pdf)|*.pdf" : "CSV file (*.csv)|*.csv",
                DefaultExt = "." + extension,
                AddExtension = true,
                OverwritePrompt = true
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                export(dialog.FileName);
                MessageBox.Show("Report exported successfully.", "Export complete",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to export the report.\n\n" + ex.Message,
                    "Export failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}