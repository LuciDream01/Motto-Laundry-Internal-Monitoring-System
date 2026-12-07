
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using MottoLaundry.Models;
using MottoLaundry.Services;
using MottoLaundry.ViewModel;

namespace MottoLaundry.Views.Dashboard
{
    public partial class DashboardView : UserControl
    {
        // ==========================================
        // VIEW MODELS
        // ==========================================

        private readonly CustomerRecordViewModel
            _customerRecordViewModel;

        private readonly DashboardViewModel
            _dashboardViewModel;

        // ==========================================
        // DASHBOARD DISPATCH
        // ==========================================

        private readonly StatusMonitoringService _dispatchService =
            new StatusMonitoringService();

        private bool _isDispatching;

        public event EventHandler? NavigateToStatusMonitoringRequested;

        public event EventHandler? NavigateToReportsRequested;

        // ==========================================
        // CHART CONFIGURATION
        // ==========================================

        private const double ChartSize = 180;

        private const double ChartCenter = 90;

        private const double OuterRadius = 86;

        private const double InnerRadius = 46;

        // ==========================================
        // CONSTRUCTOR
        // ==========================================

        public DashboardView(
            CustomerRecordViewModel viewModel)
        {
            InitializeComponent();

            _customerRecordViewModel = viewModel ??
                throw new ArgumentNullException(
                    nameof(viewModel));

            _dashboardViewModel =
                new DashboardViewModel();

            DataContext = _dashboardViewModel;

            Loaded += DashboardView_Loaded;

            Unloaded += DashboardView_Unloaded;
        }

        // ==========================================
        // STATUS MONITORING NAVIGATION
        // ==========================================

        private void ViewStatusMonitoring_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isDispatching)
                return;

            NavigateToStatusMonitoringRequested?.Invoke(
                this,
                EventArgs.Empty);
        }

        // ==========================================
        // DASHBOARD LOADED
        // ==========================================

        private void ViewReports_Click(object sender, RoutedEventArgs e)
        {
            if (_isDispatching)
                return;

            NavigateToReportsRequested?.Invoke(this, EventArgs.Empty);
        }

        private async void DashboardView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            _dashboardViewModel.PropertyChanged -=
                DashboardViewModel_PropertyChanged;

            _dashboardViewModel.PropertyChanged +=
                DashboardViewModel_PropertyChanged;

            ClearDataGridSelections();

            DrawOrderStatusDistribution();

            await RefreshDashboardAsync();
        }

        // ==========================================
        // DASHBOARD UNLOADED
        // ==========================================

        private void DashboardView_Unloaded(
            object sender,
            RoutedEventArgs e)
        {
            _dashboardViewModel.PropertyChanged -=
                DashboardViewModel_PropertyChanged;
        }

        // ==========================================
        // PROPERTY CHANGE NOTIFICATION
        // ==========================================

        private void DashboardViewModel_PropertyChanged(
            object? sender,
            PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(
                    e.PropertyName) ||

                e.PropertyName ==
                    nameof(DashboardViewModel.Metrics))
            {
                DrawOrderStatusDistribution();
            }
        }

        // ==========================================
        // REFRESH DASHBOARD
        // ==========================================

        public async Task RefreshDashboardAsync()
        {
            if (_dashboardViewModel.IsLoading)
                return;

            txtLoadingStatus.Text =
                "Loading dashboard data...";

            try
            {
                await _dashboardViewModel
                    .LoadDashboardAsync();

                DrawOrderStatusDistribution();

                ClearDataGridSelections();

                txtLoadingStatus.Text = "";
            }
            catch (Exception ex)
            {
                txtLoadingStatus.Text =
                    "Unable to load dashboard data.";

                MessageBox.Show(
                    "Unable to load dashboard data.\n\n" +
                    ex.Message,
                    "Dashboard Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ==========================================
        // INDIVIDUAL ORDER DISPATCH
        // ==========================================

        private async void DispatchButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isDispatching ||
                _dashboardViewModel.IsLoading)
            {
                return;
            }

            if (sender is not Button button ||
                button.Tag is not OrderModel order)
            {
                return;
            }

            if (order.IsDispatched)
                return;

            if (!string.Equals(order.ServiceStatus, "In Storage",
                StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    "Complete packing and assign storage before dispatching.",
                    "Order Not Ready",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            var confirmation = MessageBox.Show(
                $"Dispatch order {order.TrackingNumber}?",
                "Confirm Dispatch",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmation != MessageBoxResult.Yes)
            {
                return;
            }

            _isDispatching = true;
            dgReadyForPickup.IsEnabled = false;

            try
            {
                await _dispatchService.DispatchAsync(order);

                // Synchronize the existing shared order collection.
                foreach (OrderModel sharedOrder in
                    _customerRecordViewModel.Orders)
                {
                    if (!string.Equals(
                        sharedOrder.TrackingNumber,
                        order.TrackingNumber,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    sharedOrder.DispatchedDate = order.DispatchedDate;
                    sharedOrder.ScheduleStatus = order.ScheduleStatus;
                    sharedOrder.IsDispatched = order.IsDispatched;
                    sharedOrder.ServiceStatus = order.ServiceStatus;
                    sharedOrder.ProgressStage = order.ProgressStage;
                    break;
                }

                _dashboardViewModel.ReadyForPickup.Remove(order);

                await RefreshDashboardAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Dispatch Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                _isDispatching = false;
                dgReadyForPickup.IsEnabled = true;
            }
        }

        // ==========================================
        // CLEAR DATAGRID SELECTIONS
        // ==========================================

        private void ClearDataGridSelections()
        {
            dgOrderIssues.UnselectAll();

            dgOrderIssues.SelectedIndex = -1;

            dgTeamPerformance.UnselectAll();

            dgTeamPerformance.SelectedIndex = -1;

            dgReadyForPickup.UnselectAll();

            dgReadyForPickup.SelectedIndex = -1;
        }

        // ==========================================
        // ORDER STATUS DISTRIBUTION CHART
        // ==========================================

        private void DrawOrderStatusDistribution()
        {
            DoughnutCanvas.Children.Clear();

            DashboardModel metrics =
                _dashboardViewModel.Metrics;

            // ======================================
            // DRAW EMPTY CHART BACKGROUND
            // ======================================

            DrawChartBackground();

            // No records available.

            if (metrics.TotalOrders <= 0)
                return;

            // ======================================
            // CHART DATA
            // ======================================

            int[] values =
            {
                metrics.OnScheduleCount,

                metrics.DelayedCount,

                metrics.WithIssuesCount
            };

            Color[] colors =
            {
                Color.FromRgb(39, 182, 87),

                Color.FromRgb(240, 32, 50),

                Color.FromRgb(255, 136, 28)
            };

            string[] labels =
            {
                "On Schedule",

                "Delayed",

                "With Issues"
            };

            // Start from the top of the circle.

            double startAngle = -90;

            // ======================================
            // DRAW CHART SEGMENTS
            // ======================================

            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] <= 0)
                    continue;

                double percentage =
                    (double)values[i] /
                    metrics.TotalOrders;

                double sweepAngle =
                    percentage * 360;

                DrawDoughnutSegment(
                    startAngle,
                    sweepAngle,
                    colors[i],
                    labels[i],
                    values[i],
                    percentage * 100);

                startAngle += sweepAngle;
            }
        }

        // ==========================================
        // EMPTY CHART BACKGROUND
        // ==========================================

        private void DrawChartBackground()
        {
            double thickness =
                OuterRadius - InnerRadius;

            double diameter =
                OuterRadius + InnerRadius;

            var background = new Ellipse
            {
                Width = diameter,

                Height = diameter,

                Stroke = new SolidColorBrush(
                    Color.FromRgb(232, 232, 232)),

                StrokeThickness = thickness,

                Fill = Brushes.Transparent,

                IsHitTestVisible = false
            };

            Canvas.SetLeft(
                background,
                (ChartSize - diameter) / 2);

            Canvas.SetTop(
                background,
                (ChartSize - diameter) / 2);

            // Ellipse stroke is drawn inside its
            // arranged bounds. Use explicit geometry
            // for the full doughnut background.

            var backgroundGeometry =
                new CombinedGeometry(
                    GeometryCombineMode.Exclude,

                    new EllipseGeometry(
                        new Point(
                            ChartCenter,
                            ChartCenter),
                        OuterRadius,
                        OuterRadius),

                    new EllipseGeometry(
                        new Point(
                            ChartCenter,
                            ChartCenter),
                        InnerRadius,
                        InnerRadius));

            var backgroundPath = new Path
            {
                Data = backgroundGeometry,

                Fill = new SolidColorBrush(
                    Color.FromRgb(232, 232, 232)),

                IsHitTestVisible = false
            };

            DoughnutCanvas.Children.Add(
                backgroundPath);
        }

        // ==========================================
        // DRAW INDIVIDUAL DOUGHNUT SEGMENT
        // ==========================================

        private void DrawDoughnutSegment(
            double startAngle,
            double sweepAngle,
            Color color,
            string label,
            int count,
            double percentage)
        {
            if (sweepAngle <= 0)
                return;

            // ======================================
            // HANDLE FULL CIRCLE
            // ======================================

            if (sweepAngle >= 359.9999)
            {
                DrawFullDoughnut(
                    color,
                    label,
                    count,
                    percentage);

                return;
            }

            double endAngle =
                startAngle + sweepAngle;

            // ======================================
            // CALCULATE SEGMENT POINTS
            // ======================================

            Point outerStart =
                GetCirclePoint(
                    OuterRadius,
                    startAngle);

            Point outerEnd =
                GetCirclePoint(
                    OuterRadius,
                    endAngle);

            Point innerStart =
                GetCirclePoint(
                    InnerRadius,
                    startAngle);

            Point innerEnd =
                GetCirclePoint(
                    InnerRadius,
                    endAngle);

            bool isLargeArc =
                sweepAngle > 180;

            // ======================================
            // CREATE SEGMENT GEOMETRY
            // ======================================

            var geometry =
                new StreamGeometry();

            using (StreamGeometryContext context =
                geometry.Open())
            {
                context.BeginFigure(
                    outerStart,
                    true,
                    true);

                // Outer arc.

                context.ArcTo(
                    outerEnd,

                    new Size(
                        OuterRadius,
                        OuterRadius),

                    0,

                    isLargeArc,

                    SweepDirection.Clockwise,

                    true,

                    false);

                // Connect to inner arc.

                context.LineTo(
                    innerEnd,
                    true,
                    false);

                // Inner arc.

                context.ArcTo(
                    innerStart,

                    new Size(
                        InnerRadius,
                        InnerRadius),

                    0,

                    isLargeArc,

                    SweepDirection.Counterclockwise,

                    true,

                    false);
            }

            geometry.Freeze();

            // ======================================
            // CREATE SEGMENT PATH
            // ======================================

            var segment = new Path
            {
                Data = geometry,

                Fill = new SolidColorBrush(color),

                ToolTip =
                    $"{label}\n" +
                    $"Orders: {count}\n" +
                    $"Percentage: {percentage:0.#}%"
            };

            DoughnutCanvas.Children.Add(
                segment);
        }

        // ==========================================
        // DRAW FULL DOUGHNUT
        // ==========================================

        private void DrawFullDoughnut(
            Color color,
            string label,
            int count,
            double percentage)
        {
            var geometry =
                new CombinedGeometry(
                    GeometryCombineMode.Exclude,

                    new EllipseGeometry(
                        new Point(
                            ChartCenter,
                            ChartCenter),
                        OuterRadius,
                        OuterRadius),

                    new EllipseGeometry(
                        new Point(
                            ChartCenter,
                            ChartCenter),
                        InnerRadius,
                        InnerRadius));

            var segment = new Path
            {
                Data = geometry,

                Fill = new SolidColorBrush(color),

                ToolTip =
                    $"{label}\n" +
                    $"Orders: {count}\n" +
                    $"Percentage: {percentage:0.#}%"
            };

            DoughnutCanvas.Children.Add(
                segment);
        }

        // ==========================================
        // CALCULATE CIRCLE POINT
        // ==========================================

        private static Point GetCirclePoint(
            double radius,
            double angle)
        {
            double radians =
                angle * Math.PI / 180;

            double x =
                ChartCenter +
                radius * Math.Cos(radians);

            double y =
                ChartCenter +
                radius * Math.Sin(radians);

            return new Point(x, y);
        }
    }
}
