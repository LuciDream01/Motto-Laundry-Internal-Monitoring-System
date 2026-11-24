using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace MottoLaundry.Views.StatusMonitoring
{
    /// <summary>
    /// Displays an enlarged preview of an uploaded order photo.
    /// Supports both active and dispatched orders.
    /// </summary>
    public partial class PhotoPreviewWindow : Window
    {
        // =====================================================
        // SECTION 1: CONSTRUCTOR
        // =====================================================

        public PhotoPreviewWindow(
            BitmapImage photo,
            string trackingNumber,
            DateTime uploadedAt)
        {
            InitializeComponent();

            if (photo == null)
            {
                throw new ArgumentNullException(nameof(photo));
            }

            // DISPLAY THE ORIGINAL PHOTO

            imgPreview.Source = photo;

            // DISPLAY TRACKING NUMBER

            txtTrackingNumber.Text =
                $"Tracking Number: {trackingNumber}";

            // DISPLAY UPLOAD DATE AND TIME

            txtUploadedAt.Text =
                $"Uploaded: {uploadedAt:MMMM dd, yyyy hh:mm tt}";

            // WINDOW TITLE

            Title = $"Photo Preview - {trackingNumber}";

            // PREVENT THE WINDOW FROM EXCEEDING
            // THE AVAILABLE SCREEN SIZE

            MaxWidth = SystemParameters.WorkArea.Width;
            MaxHeight = SystemParameters.WorkArea.Height;

            Width = Math.Min(
                Width,
                SystemParameters.WorkArea.Width);

            Height = Math.Min(
                Height,
                SystemParameters.WorkArea.Height);
        }

        // =====================================================
        // SECTION 2: CLOSE BUTTON
        // =====================================================

        /// <summary>
        /// Closes the enlarged photo preview.
        /// </summary>
        private void btnClose_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }

        // =====================================================
        // SECTION 3: KEYBOARD SHORTCUT
        // =====================================================

        /// <summary>
        /// Allows the user to close the preview
        /// by pressing the ESC key.
        /// </summary>
        private void Window_PreviewKeyDown(
            object sender,
            KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;

                Close();
            }
        }

        // =====================================================
        // SECTION 4: DRAGGABLE WINDOW HEADER
        // =====================================================

        /// <summary>
        /// Allows the custom window to be moved
        /// by dragging its header.
        /// </summary>
        private void Header_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed)
                return;

            if (btnClose.IsMouseOver)
                return;

            DragMove();
        }

        // =====================================================
        // SECTION 5: RESOURCE CLEANUP
        // =====================================================

        /// <summary>
        /// Releases the displayed image reference
        /// when the preview window closes.
        /// </summary>
        protected override void OnClosed(EventArgs e)
        {
            imgPreview.Source = null;

            base.OnClosed(e);
        }
    }
}