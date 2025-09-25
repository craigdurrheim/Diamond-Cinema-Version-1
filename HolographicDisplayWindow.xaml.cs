using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Forms;          // for Screen
using System.Drawing;
using Screen = System.Windows.Forms.Screen;

namespace Diamond_Cinema
{
    public partial class HolographicDisplayWindow : Window
    {
        private readonly Screen _targetScreen;

        public HolographicDisplayWindow(Screen targetScreen)
        {
            InitializeComponent();
            _targetScreen = targetScreen;

            Loaded += OnLoaded;
            PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) ExitFullScreen(); };
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // 1) Move + size to TV’s working area
            var wa = _targetScreen.WorkingArea;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = wa.Left;
            Top = wa.Top;
            Width = wa.Width;
            Height = wa.Height;

            // 2) Go full-screen
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
        }

        public void UpdateImage(Bitmap bmp)
        {
            using var ms = new MemoryStream();
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Bmp);
            ms.Seek(0, SeekOrigin.Begin);

            var decoder = new BmpBitmapDecoder(
                ms,
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);

            ProcessedImage.Source = decoder.Frames[0];
        }

        private void ExitFullScreenButton_Click(object sender, RoutedEventArgs e)
            => ExitFullScreen();

        private void ExitFullScreen()
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            WindowState = WindowState.Normal;
            Topmost = false;
        }
    }
}
