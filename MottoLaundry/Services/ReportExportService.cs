using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MottoLaundry.ViewModel;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace MottoLaundry.Services
{
    // Generates reports from the currently loaded, filtered report data.
    // Requires PDFsharp-WPF 6.2.4 (or a compatible 6.x version).
    public static class ReportExportService
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private static string Number(double value) => value.ToString("0.##", Invariant);
        private static string Date(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", Invariant);

        private static string CsvCell(string? value)
        {
            value ??= "";
            // Prevent text from being interpreted as a spreadsheet formula.
            string trimmed = value.TrimStart();
            if (trimmed.Length > 0 && "=+-@".IndexOf(trimmed[0]) >= 0 ||
                value.StartsWith("\t") || value.StartsWith("\r") || value.StartsWith("\n"))
                value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static void WriteCsv(string path, string[] header, IEnumerable<string[]> rows)
        {
            using var writer = new StreamWriter(path, false, new UTF8Encoding(true));
            writer.NewLine = "\r\n";
            writer.WriteLine(string.Join(",", header.Select(CsvCell)));
            foreach (var row in rows)
                writer.WriteLine(string.Join(",", row.Select(CsvCell)));
        }

        private static readonly string[] TeamHeader =
            { "Name", "Washing", "Drying", "Folding", "Packing", "Total processed" };

        private static IEnumerable<string[]> TeamRows(ReportViewModel vm) =>
            vm.EmployeePerformance.Select(e => new[] { e.EmployeeName,
                e.Washing.ToString(Invariant), e.Drying.ToString(Invariant),
                e.Folding.ToString(Invariant), e.Packing.ToString(Invariant),
                e.TotalProcessedOrders.ToString(Invariant) });

        public static void ExportTeamCsv(string path, ReportViewModel vm) =>
            WriteCsv(path, new[] { "staff_name", "washing", "drying", "folding", "packing", "total_processed" }, TeamRows(vm));

        public static void ExportOrdersCsv(string path, ReportViewModel vm) =>
            WriteCsv(path, new[] { "tracking_number", "customer_name", "service_code", "load_kg",
                "quantity_in", "status", "intake_date", "dispatch_date", "turnaround_hours", "issue_note" },
                vm.CompletedOrderRecords.Select(o => new[] { o.TrackingNumber, o.CustomerName,
                    o.ServiceCode, Number(o.Load), o.QuantityIn.ToString(Invariant), o.Status,
                    Date(o.IntakeDate), Date(o.DispatchedDate), Number(o.Hours), o.IssueNote }));

        public static void ExportPerformancePdf(string path, ReportViewModel vm)
        {
            using var report = new PdfReport(vm.ReportingPeriod + " Performance Report", vm.ReportingDateDisplay);
            report.Intro("Orders, turnaround time, team output and issues for the selected period.");
            report.Metrics(new[] { "Average turnaround", "On Schedule", "Delayed", "With issues" },
                new[] { vm.AverageTurnaroundDisplay, vm.OnScheduleDisplay, vm.DelayedDisplay, vm.IssuesDisplay });
            report.Trend(vm.ChartPoints);
            report.Table("Team performance", TeamHeader, new double[] { .30, .13, .13, .13, .13, .18 }, TeamRows(vm));
            report.Table("Order issues", new[] { "Tracking #", "Note", "Status" }, new double[] { .20, .60, .20 },
                vm.OrderIssues.Concat(vm.ResolvedOrderIssues).Select(o => new[] { o.TrackingNumber, o.Notes ?? "", o.IssueStatus == "Issue" ? "Open" : "Resolved" }));
            report.Table("Completed order record", new[] { "Tracking #", "Service", "Load (kg)", "Intake Date", "Dispatch Date", "Hours" },
                new double[] { .15, .23, .10, .21, .21, .10 }, OrderSummaryRows(vm));
            report.Save(path);
        }

        public static void ExportTeamPdf(string path, ReportViewModel vm)
        {
            using var report = new PdfReport("Team Performance", vm.ReportingDateDisplay);
            report.Intro("Distinct dispatched orders processed by each employee in the selected period.");
            var employees = vm.EmployeePerformance.OrderByDescending(e => e.TotalProcessedOrders).ThenBy(e => e.EmployeeName).ToList();
            int best = employees.Count == 0 ? 0 : employees[0].TotalProcessedOrders;
            string top = best == 0 ? "No processed orders" : string.Join(", ", employees.Where(e => e.TotalProcessedOrders == best).Select(e => e.EmployeeName));
            report.Section("Top performer(s) of the period");
            report.Paragraph(top + (best > 0 ? " — " + best.ToString(Invariant) + " orders each" : ""));
            report.Section("Total orders processed");
            foreach (var employee in employees)
                report.Bar(employee.EmployeeName, employee.TotalProcessedOrders, best);
            if (employees.Count == 0) report.Paragraph("No employee records.");
            report.Table("Breakdown by stage", TeamHeader, new double[] { .30, .13, .13, .13, .13, .18 }, TeamRows(vm));
            report.Save(path);
        }

        private static IEnumerable<string[]> OrderSummaryRows(ReportViewModel vm) =>
            vm.CompletedOrderRecords.Select(o => new[] { o.TrackingNumber, o.Service, Number(o.Load), Date(o.IntakeDate), Date(o.DispatchedDate), Number(o.Hours) });

        public static void ExportOrdersPdf(string path, ReportViewModel vm)
        {
            using var report = new PdfReport("Order Record", vm.ReportingDateDisplay);
            report.Intro("Orders dispatched in the selected period. Turnaround is measured from intake to dispatch.");
            report.Table("Completed orders", new[] { "Tracking #", "Customer / service", "Load / pieces", "Intake Date", "Dispatch Date / hours", "Status / note" },
                new double[] { .14, .20, .12, .18, .18, .18 }, vm.CompletedOrderRecords.Select(o => new[] {
                    o.TrackingNumber, o.CustomerName + "\n" + o.ServiceCode,
                    Number(o.Load) + " kg\n" + o.QuantityIn.ToString(Invariant) + " pcs",
                    Date(o.IntakeDate),
                    Date(o.DispatchedDate) + "\n" + Number(o.Hours) + " hrs",
                    o.Status + (string.IsNullOrWhiteSpace(o.IssueNote) ? "" : "\n" + o.IssueNote) }));
            report.Save(path);
        }

        // Vector PDF layout with repeated headers, wrapped table rows and automatic pagination.
        private sealed class PdfReport : IDisposable
        {
            private readonly PdfDocument document = new PdfDocument();
            private readonly string title, period;
            private readonly DateTime generated = DateTime.Now;
            private readonly XSolidBrush navy = new XSolidBrush(XColor.FromArgb(8, 6, 94));
            private readonly XSolidBrush muted = new XSolidBrush(XColor.FromArgb(87, 92, 120));
            private readonly XSolidBrush pale = new XSolidBrush(XColor.FromArgb(235, 237, 249));
            private readonly XPen rule = new XPen(XColor.FromArgb(222, 225, 239), .7);
            private readonly XFont body = new XFont("Arial", 9, XFontStyleEx.Regular);
            private readonly XFont small = new XFont("Arial", 8, XFontStyleEx.Regular);
            private readonly XFont bold = new XFont("Arial", 10, XFontStyleEx.Bold);
            private readonly XFont heading = new XFont("Arial", 17, XFontStyleEx.Bold);
            private XGraphics gfx = null!;
            private PdfPage page = null!;
            private double y;
            private const double Margin = 34, Line = 12;
            private double Width => page.Width.Point - 2 * Margin;
            private double Bottom => page.Height.Point - 43;

            public PdfReport(string title, string period)
            {
                this.title = title;
                this.period = period;
                document.Info.Title = title;
                document.Info.Author = "Motto Internal Management";
                NewPage();
            }

            private void Text(string value, XFont font, XBrush brush, double x, double top, double width, double height = 12, bool right = false)
            {
                gfx.DrawString(value, font, brush, new XRect(x, top, Math.Max(1, width), height),
                    right ? XStringFormats.CenterRight : XStringFormats.CenterLeft);
            }

            private void NewPage()
            {
                if (gfx != null) gfx.Dispose();
                page = document.AddPage();
                page.Size = PageSize.A4;
                gfx = XGraphics.FromPdfPage(page);
                gfx.DrawRectangle(navy, 0, 0, page.Width.Point, 77);
                Text("motto", new XFont("Arial", 22, XFontStyleEx.Bold), XBrushes.White, Margin, 15, 150, 29);
                Text("INTERNAL MANAGEMENT", small, XBrushes.White, Margin, 47, 180);
                Text(title, bold, XBrushes.White, 220, 20, page.Width.Point - 220 - Margin, 16, true);
                Text(period, small, XBrushes.White, 220, 40, page.Width.Point - 220 - Margin, 13, true);
                y = 96;
                Text(title, heading, navy, Margin, y, Width, 24);
                y += 32;
            }

            private void Ensure(double height)
            {
                if (y + height > Bottom) NewPage();
            }

            private List<string> Wrap(string? value, double width, XFont font)
            {
                var lines = new List<string>();
                foreach (string paragraph in (value ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace('\t', ' ').Split('\n'))
                {
                    string line = "";
                    // Split on text elements so long notes and long names never overlap cells.
                    var elements = StringInfo.GetTextElementEnumerator(paragraph);
                    while (elements.MoveNext())
                    {
                        string next = elements.GetTextElement();
                        if (line.Length > 0 && gfx.MeasureString(line + next, font).Width > width)
                        {
                            lines.Add(line);
                            line = "";
                        }
                        line += next;
                    }
                    lines.Add(line);
                }
                return lines;
            }

            public void Intro(string text) { Paragraph(text); y += 8; }

            public void Paragraph(string text)
            {
                foreach (string line in Wrap(text, Width, body))
                {
                    Ensure(Line);
                    Text(line, body, muted, Margin, y, Width);
                    y += Line;
                }
                y += 5;
            }

            public void Section(string titleText)
            {
                Ensure(40);
                Text(titleText.ToUpperInvariant(), bold, navy, Margin, y, Width, 15);
                y += 20;
            }

            public void Metrics(string[] labels, string[] values)
            {
                Ensure(61);
                double w = (Width - 18) / 4;
                for (int i = 0; i < 4; i++)
                {
                    double x = Margin + i * (w + 6);
                    gfx.DrawRectangle(rule, x, y, w, 48);
                    gfx.DrawString(labels[i], small, muted, new XRect(x + 2, y + 6, w - 4, 12), XStringFormats.Center);
                    gfx.DrawString(values[i], new XFont("Arial", 13, XFontStyleEx.Bold), navy,
                        new XRect(x + 2, y + 20, w - 4, 22), XStringFormats.Center);
                }
                y += 62;
            }

            public void Trend(IReadOnlyList<ReportViewModel.ReportChartPoint> points)
            {
                Ensure(178);
                Section("Turnaround time trend");
                var valid = points.Where(p => p.AverageHours.HasValue).ToList();
                if (valid.Count == 0) { Paragraph("No dispatched orders in this period."); return; }
                double max = Math.Max(1, Math.Ceiling(valid.Max(p => p.AverageHours!.Value) / 5) * 5);
                double left = Margin + 34, right = Margin + Width - 16, top = y + 5, height = 104;
                for (int i = 0; i <= 4; i++)
                {
                    double yy = top + height - i * height / 4;
                    gfx.DrawLine(rule, left, yy, right, yy);
                    Text(Number(max * i / 4) + "h", small, muted, Margin, yy - 6, 32);
                }
                XPoint? previous = null;
                var pen = new XPen(navy.Color, 1.6);
                for (int i = 0; i < points.Count; i++)
                {
                    double x = points.Count == 1 ? (left + right) / 2 : left + (right - left) * i / (points.Count - 1);
                    gfx.DrawString(points[i].Label, small, muted, new XRect(x - 25, top + height + 6, 50, 14), XStringFormats.Center);
                    if (!points[i].AverageHours.HasValue) { previous = null; continue; }
                    var current = new XPoint(x, top + height - height * points[i].AverageHours!.Value / max);
                    if (previous.HasValue) gfx.DrawLine(pen, previous.Value, current);
                    gfx.DrawEllipse(navy, current.X - 2.5, current.Y - 2.5, 5, 5);
                    previous = current;
                }
                y = top + height + 28;
            }

            public void Bar(string name, int value, int maximum)
            {
                var labels = Wrap(name, 133, body);
                double h = Math.Max(20, labels.Count * Line + 5);
                Ensure(h);
                for (int i = 0; i < labels.Count; i++) Text(labels[i], body, navy, Margin, y + i * Line, 133);
                double x = Margin + 140, w = Width - 174;
                gfx.DrawRectangle(pale, x, y + 3, w, 9);
                if (maximum > 0 && value > 0) gfx.DrawRectangle(navy, x, y + 3, w * value / maximum, 9);
                Text(value.ToString(Invariant), bold, navy, x + w + 4, y, 29, 15, true);
                y += h;
            }

            public void Table(string titleText, string[] headers, double[] fractions, IEnumerable<string[]> source)
            {
                Ensure(60);
                Section(titleText);
                double[] widths = fractions.Select(f => f * Width).ToArray();
                double headerHeight = headers.Select((h, i) => Wrap(h, widths[i] - 8, bold).Count).Max() * Line + 8;
                void Header()
                {
                    gfx.DrawRectangle(pale, Margin, y, Width, headerHeight);
                    double x = Margin;
                    for (int i = 0; i < headers.Length; i++)
                    {
                        var lines = Wrap(headers[i], widths[i] - 8, bold);
                        for (int j = 0; j < lines.Count; j++) Text(lines[j], bold, navy, x + 4, y + 4 + j * Line, widths[i] - 8);
                        x += widths[i];
                    }
                    y += headerHeight;
                }
                Header();
                bool any = false;
                foreach (string[] row in source)
                {
                    any = true;
                    var cells = row.Select((v, i) => Wrap(v, widths[i] - 8, body)).ToArray();
                    int count = cells.Max(c => c.Count), offset = 0;
                    while (offset < count)
                    {
                        int fit = (int)Math.Floor((Bottom - y - 8) / Line);
                        if (fit < 1 || (offset == 0 && count <= 35 && fit < count))
                        {
                            NewPage(); Section(titleText + " (continued)"); Header();
                            fit = Math.Max(1, (int)Math.Floor((Bottom - y - 8) / Line));
                        }
                        int take = Math.Min(fit, count - offset);
                        double x = Margin;
                        for (int i = 0; i < cells.Length; i++)
                        {
                            for (int j = 0; j < take && offset + j < cells[i].Count; j++)
                                Text(cells[i][offset + j], body, navy, x + 4, y + 4 + j * Line, widths[i] - 8);
                            x += widths[i];
                        }
                        y += take * Line + 8;
                        gfx.DrawLine(rule, Margin, y, Margin + Width, y);
                        offset += take;
                    }
                }
                if (!any) Paragraph("No records for the selected period.");
                y += 14;
            }

            public void Save(string path)
            {
                gfx.Dispose();
                gfx = null!;
                for (int i = 0; i < document.Pages.Count; i++)
                {
                    var p = document.Pages[i];
                    using var footer = XGraphics.FromPdfPage(p, XGraphicsPdfPageOptions.Append);
                    double yy = p.Height.Point - 31;
                    footer.DrawLine(rule, Margin, yy - 5, p.Width.Point - Margin, yy - 5);
                    footer.DrawString("Generated by Motto Internal Management · " + Date(generated), small, muted,
                        new XRect(Margin, yy, p.Width.Point - 2 * Margin - 75, 15), XStringFormats.CenterLeft);
                    footer.DrawString($"Page {i + 1} of {document.Pages.Count}", small, muted,
                        new XRect(p.Width.Point - Margin - 75, yy, 75, 15), XStringFormats.CenterRight);
                }
                document.Save(path);
            }

            public void Dispose()
            {
                gfx?.Dispose();
                document.Dispose();
            }
        }
    }
}
