using System;
using System.Windows.Controls;
using MottoLaundry.ViewModel;

namespace MottoLaundry.Views.Report
{
    /// <summary>
    /// Interaction logic for TeamPerformanceView.xaml
    /// </summary>

    public partial class TeamPerformanceView : UserControl
    {
        // =====================================================
        // SECTION 1: DEFAULT CONSTRUCTOR
        // =====================================================

        public TeamPerformanceView()
        {
            InitializeComponent();
        }

        // =====================================================
        // SECTION 2: VIEWMODEL CONSTRUCTOR
        // =====================================================

        public TeamPerformanceView(
            ReportViewModel viewModel) : this()
        {
            DataContext = viewModel ??
                throw new ArgumentNullException(
                    nameof(viewModel));
        }
    }
}