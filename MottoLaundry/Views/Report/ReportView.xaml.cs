using System;
using System.Threading.Tasks;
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

        // =====================================================
        // SECTION 2: CONSTRUCTOR
        // =====================================================

        public ReportView()
        {
            InitializeComponent();

            // Initialize the architectural dependencies.

            IOrderRepository repository =
                new OrderRepository();

            ReportService reportService =
                new ReportService(repository);

            _viewModel =
                new ReportViewModel(reportService);

            DataContext = _viewModel;

            // Display the default Order Issues UserControl.

            ShowOrderIssues();

            // Display the Team Performance UserControl.

            ShowTeamPerformance();

            // Display the Order Status Distribution UserControl.

            ShowOrderStatusDistribution();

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

            await Task.WhenAll(
                LoadOrdersAsync(),
                LoadEmployeePerformanceAsync());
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

                await _viewModel.LoadOrdersAsync();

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

                await _viewModel
                    .LoadEmployeePerformanceAsync();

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
    }
}