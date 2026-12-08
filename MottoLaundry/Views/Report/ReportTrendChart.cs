using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using MottoLaundry.ViewModel;

namespace MottoLaundry.Views.Report
{
    // Shared native WPF chart; no third-party chart library is required.
    public sealed class ReportTrendChart : FrameworkElement
    {
        public static readonly DependencyProperty PointsProperty =
            DependencyProperty.Register(nameof(Points),
                typeof(IReadOnlyList<ReportViewModel.ReportChartPoint>),
                typeof(ReportTrendChart),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public IReadOnlyList<ReportViewModel.ReportChartPoint>? Points
        {
            get => (IReadOnlyList<ReportViewModel.ReportChartPoint>?)GetValue(PointsProperty);
            set => SetValue(PointsProperty, value);
        }

        public static readonly DependencyProperty IsStatusChartProperty =
            DependencyProperty.Register(nameof(IsStatusChart), typeof(bool),
                typeof(ReportTrendChart),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool IsStatusChart
        {
            get => (bool)GetValue(IsStatusChartProperty);
            set => SetValue(IsStatusChartProperty, value);
        }

        private static readonly Brush Navy =
            new SolidColorBrush(Color.FromRgb(8, 6, 94));

        private static readonly Brush Green =
            new SolidColorBrush(Color.FromRgb(39, 166, 91));

        private static readonly Brush Red =
            new SolidColorBrush(Color.FromRgb(220, 53, 69));

        private static readonly Brush Muted =
            new SolidColorBrush(Color.FromRgb(104, 109, 129));

        private static readonly Pen GridPen =
            new Pen(
                new SolidColorBrush(Color.FromRgb(228, 230, 238)), 1);

        private FormattedText Label(
            string text,
            double size,
            Brush brush) =>
            new FormattedText(
                text,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),
                size,
                brush,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);

        private void Text(
            DrawingContext dc,
            string text,
            double x,
            double y,
            Brush brush,
            double size = 10,
            bool centered = false)
        {
            var label = Label(text, size, brush);

            dc.DrawText(
                label,
                new Point(
                    centered ? x - label.Width / 2 : x,
                    y));
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            var points = Points;

            double w = ActualWidth,
                   h = ActualHeight;

            if (w < 100 ||
                h < 85 ||
                points == null ||
                points.Count == 0)
            {
                return;
            }

            dc.PushClip(
                new RectangleGeometry(
                    new Rect(0, 0, w, h)));

            try
            {
                bool hasData = IsStatusChart
                    ? points.Any(p => p.OnSchedule + p.Delayed > 0)
                    : points.Any(p => p.AverageHours.HasValue);

                if (!hasData)
                {
                    Text(
                        dc,
                        IsStatusChart
                            ? "No Orders In Period"
                            : "No Dispatched Orders",
                        w / 2,
                        h / 2 - 8,
                        Muted,
                        11,
                        true);

                    return;
                }

                double peak = IsStatusChart
                    ? points.Max(p => p.OnSchedule + p.Delayed)
                    : points.Max(p => p.AverageHours ?? 0);

                double step = Math.Max(
                    IsStatusChart ? 1 : 0.25,
                    Math.Ceiling(peak / 4.0));

                double max = step * 4;

                double left = 34,
                       right = w - 8,
                       top = 20,
                       bottom = h - (IsStatusChart ? 43 : 26);

                double plotHeight = bottom - top;

                double slot =
                    (right - left) / points.Count;

                if (plotHeight <= 0 || slot <= 0)
                    return;

                Text(
                    dc,
                    IsStatusChart ? "Orders Dispatched" : "Hours",
                    2,
                    0,
                    Muted);

                for (int i = 0; i <= 4; i++)
                {
                    double y =
                        bottom - plotHeight * i / 4;

                    dc.DrawLine(
                        GridPen,
                        new Point(left, y),
                        new Point(right, y));

                    var tick = Label(
                        (step * i).ToString("0.##"),
                        10,
                        Muted);

                    dc.DrawText(
                        tick,
                        new Point(
                            left - tick.Width - 4,
                            y - tick.Height / 2));
                }

                Point? previous = null;

                for (int i = 0; i < points.Count; i++)
                {
                    var p = points[i];

                    double x =
                        left + slot * (i + 0.5);

                    var tick = Label(p.Label, 9, Muted);

                    if (tick.Width <= slot || i % 2 == 0)
                    {
                        Text(
                            dc,
                            p.Label,
                            x,
                            bottom + 5,
                            Muted,
                            9,
                            true);
                    }

                    if (IsStatusChart)
                    {
                        double y = bottom;

                        double barWidth =
                            Math.Min(32, slot * 0.65);

                        // ON SCHEDULE

                        DrawSegment(
                            dc,
                            Green,
                            p.OnSchedule,
                            max,
                            plotHeight,
                            x,
                            barWidth,
                            ref y);

                        // DELAYED

                        DrawSegment(
                            dc,
                            Red,
                            p.Delayed,
                            max,
                            plotHeight,
                            x,
                            barWidth,
                            ref y);
                    }
                    else if (p.AverageHours is double hours)
                    {
                        var current = new Point(
                            x,
                            bottom - hours / max * plotHeight);

                        if (previous.HasValue)
                        {
                            dc.DrawLine(
                                new Pen(Navy, 2),
                                previous.Value,
                                current);
                        }

                        dc.DrawEllipse(
                            Navy,
                            null,
                            current,
                            3.5,
                            3.5);

                        previous = current;
                    }
                    else
                    {
                        // Missing data is not a zero-hour observation.
                        previous = null;
                    }
                }

                if (IsStatusChart)
                {
                    double x = 3;

                    Legend(
                        dc,
                        Green,
                        "On Schedule",
                        ref x,
                        h - 16);

                    Legend(
                        dc,
                        Red,
                        "Delayed",
                        ref x,
                        h - 16);
                }
            }
            finally
            {
                dc.Pop();
            }
        }

        private static void DrawSegment(
            DrawingContext dc,
            Brush brush,
            int count,
            double max,
            double plotHeight,
            double x,
            double width,
            ref double y)
        {
            if (count <= 0)
                return;

            double height =
                count / max * plotHeight;

            y -= height;

            dc.DrawRectangle(
                brush,
                null,
                new Rect(
                    x - width / 2,
                    y,
                    width,
                    height));
        }

        private void Legend(
            DrawingContext dc,
            Brush brush,
            string text,
            ref double x,
            double y)
        {
            dc.DrawRoundedRectangle(
                brush,
                null,
                new Rect(x, y + 3, 8, 8),
                2,
                2);

            Text(
                dc,
                text,
                x + 12,
                y,
                Muted,
                9);

            x += Label(text, 9, Muted).Width + 22;
        }
    }
}