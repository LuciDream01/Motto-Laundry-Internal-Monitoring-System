using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MottoLaundry.ViewModel;

namespace MottoLaundry.Views.Report
{
    /// <summary>
    /// Interaction logic for OrderStatusDistributionView.xaml
    /// </summary>
    public partial class OrderStatusDistributionView : UserControl
    {
        // =====================================================
        // SECTION 1: VIEWMODEL
        // =====================================================

        private ReportViewModel? _viewModel;

        // =====================================================
        // SECTION 2: CHART DIMENSIONS
        // =====================================================

        private const double CenterX = 100;

        private const double CenterY = 100;

        private const double OuterRadius = 92;

        private const double InnerRadius = 46;

        // =====================================================
        // SECTION 3: DEFAULT CONSTRUCTOR
        // =====================================================

        public OrderStatusDistributionView()
        {
            InitializeComponent();

            Loaded += OrderStatusDistributionView_Loaded;

            Unloaded += OrderStatusDistributionView_Unloaded;

            DataContextChanged +=
                OrderStatusDistributionView_DataContextChanged;
        }

        // =====================================================
        // SECTION 4: VIEWMODEL CONSTRUCTOR
        // =====================================================

        public OrderStatusDistributionView(
            ReportViewModel viewModel) : this()
        {
            DataContext = viewModel ??
                throw new ArgumentNullException(
                    nameof(viewModel));
        }

        // =====================================================
        // SECTION 5: USERCONTROL LOADED
        // =====================================================

        private void OrderStatusDistributionView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            AttachViewModel(
                DataContext as ReportViewModel);

            UpdateChart();
        }

        // =====================================================
        // SECTION 6: USERCONTROL UNLOADED
        // =====================================================

        private void OrderStatusDistributionView_Unloaded(
            object sender,
            RoutedEventArgs e)
        {
            DetachViewModel();
        }

        // =====================================================
        // SECTION 7: DATACONTEXT CHANGED
        // =====================================================

        private void
            OrderStatusDistributionView_DataContextChanged(
                object sender,
                DependencyPropertyChangedEventArgs e)
        {
            if (!IsLoaded)
                return;

            AttachViewModel(
                e.NewValue as ReportViewModel);

            UpdateChart();
        }

        // =====================================================
        // SECTION 8: ATTACH VIEWMODEL
        // =====================================================

        private void AttachViewModel(
            ReportViewModel? viewModel)
        {
            // Prevent duplicate event subscriptions.

            if (ReferenceEquals(_viewModel, viewModel))
                return;

            DetachViewModel();

            _viewModel = viewModel;

            if (_viewModel != null)
            {
                _viewModel.PropertyChanged +=
                    ViewModel_PropertyChanged;
            }
        }

        // =====================================================
        // SECTION 9: DETACH VIEWMODEL
        // =====================================================

        private void DetachViewModel()
        {
            if (_viewModel != null)
            {
                _viewModel.PropertyChanged -=
                    ViewModel_PropertyChanged;
            }

            _viewModel = null;
        }

        // =====================================================
        // SECTION 10: VIEWMODEL PROPERTY CHANGED
        // =====================================================

        private void ViewModel_PropertyChanged(
            object? sender,
            PropertyChangedEventArgs e)
        {
            // Redraw whenever the distribution model
            // is replaced by the ViewModel.

            if (string.IsNullOrEmpty(e.PropertyName) ||
                e.PropertyName ==
                nameof(ReportViewModel.OrderStatusDistribution))
            {
                UpdateChart();
            }
        }

        // =====================================================
        // SECTION 11: UPDATE CHART
        // =====================================================

        private void UpdateChart()
        {
            // Clear previously rendered segments.

            OnSchedulePath.Data = Geometry.Empty;

            DelayedPath.Data = Geometry.Empty;

            WithIssuesPath.Data = Geometry.Empty;

            if (_viewModel == null)
                return;

            var distribution =
                _viewModel.OrderStatusDistribution;

            // Display only the gray background
            // when there are no existing orders.

            if (distribution.TotalOrders <= 0)
                return;

            // Calculate segment angles from actual counts.
            // A complete circle contains 360 degrees.

            double onScheduleAngle =
                (double)distribution.OnScheduleCount /
                distribution.TotalOrders * 360.0;

            double delayedAngle =
                (double)distribution.DelayedCount /
                distribution.TotalOrders * 360.0;

            double withIssuesAngle =
                (double)distribution.WithIssuesCount /
                distribution.TotalOrders * 360.0;

            // Start at the top of the chart.

            double currentAngle = -90.0;

            // =============================================
            // ON SCHEDULE SEGMENT
            // =============================================

            OnSchedulePath.Data =
                CreateDoughnutSegment(
                    currentAngle,
                    onScheduleAngle);

            currentAngle += onScheduleAngle;

            // =============================================
            // WITH ISSUES SEGMENT
            // =============================================

            WithIssuesPath.Data =
                CreateDoughnutSegment(
                    currentAngle,
                    withIssuesAngle);

            currentAngle += withIssuesAngle;

            // =============================================
            // DELAYED SEGMENT
            // =============================================

            DelayedPath.Data =
                CreateDoughnutSegment(
                    currentAngle,
                    delayedAngle);
        }

        // =====================================================
        // SECTION 12: CREATE DOUGHNUT SEGMENT
        // =====================================================

        private Geometry CreateDoughnutSegment(
            double startAngle,
            double sweepAngle)
        {
            // Do not render categories with zero orders.

            if (sweepAngle <= 0)
                return Geometry.Empty;

            // Handle a complete 100% doughnut.
            //
            // A normal ArcSegment cannot reliably render
            // a complete circle with identical start
            // and end points.

            if (sweepAngle >= 359.999999)
            {
                var outerCircle =
                    new EllipseGeometry(
                        new Point(CenterX, CenterY),
                        OuterRadius,
                        OuterRadius);

                var innerCircle =
                    new EllipseGeometry(
                        new Point(CenterX, CenterY),
                        InnerRadius,
                        InnerRadius);

                return new CombinedGeometry(
                    GeometryCombineMode.Exclude,
                    outerCircle,
                    innerCircle);
            }

            // Calculate the ending angle.

            double endAngle =
                startAngle + sweepAngle;

            // Calculate the four boundary points.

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

            // Determine whether the arc exceeds
            // half of the circle.

            bool isLargeArc =
                sweepAngle > 180.0;

            // Initialize the segment figure.

            var figure = new PathFigure
            {
                StartPoint = outerStart,
                IsClosed = true,
                IsFilled = true
            };

            // Draw the outer curved boundary.

            figure.Segments.Add(
                new ArcSegment
                {
                    Point = outerEnd,

                    Size = new Size(
                        OuterRadius,
                        OuterRadius),

                    RotationAngle = 0,

                    IsLargeArc = isLargeArc,

                    SweepDirection =
                        SweepDirection.Clockwise
                });

            // Connect the outer boundary
            // to the inner boundary.

            figure.Segments.Add(
                new LineSegment
                {
                    Point = innerEnd
                });

            // Draw the inner curved boundary
            // in the opposite direction.

            figure.Segments.Add(
                new ArcSegment
                {
                    Point = innerStart,

                    Size = new Size(
                        InnerRadius,
                        InnerRadius),

                    RotationAngle = 0,

                    IsLargeArc = isLargeArc,

                    SweepDirection =
                        SweepDirection.Counterclockwise
                });

            // Close the segment.

            figure.Segments.Add(
                new LineSegment
                {
                    Point = outerStart
                });

            // Return the completed geometry.

            var geometry = new PathGeometry();

            geometry.Figures.Add(figure);

            return geometry;
        }

        // =====================================================
        // SECTION 13: CALCULATE CIRCLE POINT
        // =====================================================

        private Point GetCirclePoint(
            double radius,
            double angle)
        {
            // Convert degrees into radians.

            double radians =
                angle * Math.PI / 180.0;

            // Calculate the point coordinates.

            double x =
                CenterX + radius * Math.Cos(radians);

            double y =
                CenterY + radius * Math.Sin(radians);

            return new Point(x, y);
        }
    }
}