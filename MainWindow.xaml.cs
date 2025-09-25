using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Timers;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;
using PixelFormat = System.Drawing.Imaging.PixelFormat;
using Screen = System.Windows.Forms.Screen;

namespace Diamond_Cinema
{
    public partial class MainWindow : Window
    {
        private DxScreenCapturer dxCapturer;
        private System.Timers.Timer captureTimer;
        private HolographicDisplayWindow displayWindow;
        private Screen tvScreen;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void StartHolographicDisplay_Click(object sender, RoutedEventArgs e)
        {
            dxCapturer = new DxScreenCapturer();
            dxCapturer.Initialize();

            tvScreen = Screen.AllScreens.FirstOrDefault(s => !s.Primary) ?? Screen.PrimaryScreen;

            displayWindow = new HolographicDisplayWindow(tvScreen);
            displayWindow.Show();

            WindowState = WindowState.Minimized;

            captureTimer = new System.Timers.Timer(32); // exactly 60 FPS

            captureTimer.Elapsed += OnCaptureElapsed;
            captureTimer.Start();
        }

        private void OnCaptureElapsed(object sender, ElapsedEventArgs e)
        {
            Bitmap frame = dxCapturer.CaptureFrame();
            if (frame == null) return;

            using var depthMap = GenerateDepthMapFromBrightness(frame);
            using var warped = WarpFrameByDepth(frame, depthMap);
            frame.Dispose();

            displayWindow.Dispatcher.Invoke(() =>
            {
                displayWindow.UpdateImage(warped);
            });
        }

        private Bitmap GenerateDepthMapFromBrightness(Bitmap src)
        {
            int w = src.Width, h = src.Height;
            var depth = new Bitmap(w, h, PixelFormat.Format8bppIndexed);

            var pal = depth.Palette;
            for (int i = 0; i < 256; i++)
                pal.Entries[i] = System.Drawing.Color.FromArgb(i, i, i);
            depth.Palette = pal;

            var srcData = src.LockBits(new System.Drawing.Rectangle(0, 0, w, h),
                ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var dstData = depth.LockBits(new System.Drawing.Rectangle(0, 0, w, h),
                ImageLockMode.WriteOnly, PixelFormat.Format8bppIndexed);

            unsafe
            {
                byte* sPtr = (byte*)srcData.Scan0;
                byte* dPtr = (byte*)dstData.Scan0;
                for (int y = 0; y < h; y++)
                {
                    byte* sRow = sPtr + y * srcData.Stride;
                    byte* dRow = dPtr + y * dstData.Stride;
                    for (int x = 0; x < w; x++)
                    {
                        byte b = sRow[x * 4 + 0];
                        byte g = sRow[x * 4 + 1];
                        byte r = sRow[x * 4 + 2];
                        dRow[x] = (byte)((r + g + b) / 3);
                    }
                }
            }

            src.UnlockBits(srcData);
            depth.UnlockBits(dstData);
            return depth;
        }

        private Bitmap WarpFrameByDepth(Bitmap src, Bitmap depthMap)
        {
            int w = src.Width, h = src.Height;
            var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);

            var sData = src.LockBits(new System.Drawing.Rectangle(0, 0, w, h),
                ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var dData = depthMap.LockBits(new System.Drawing.Rectangle(0, 0, w, h),
                ImageLockMode.ReadOnly, PixelFormat.Format8bppIndexed);
            var oData = dst.LockBits(new System.Drawing.Rectangle(0, 0, w, h),
                ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

            unsafe
            {
                byte* sPtr = (byte*)sData.Scan0;
                byte* dPtr = (byte*)dData.Scan0;
                byte* oPtr = (byte*)oData.Scan0;

                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int depth = dPtr[y * dData.Stride + x];
                        int offsetX = (int)((depth - 128) * 0.04); // tweak effect strength
                        int sx = Math.Clamp(x + offsetX, 0, w - 1);

                        int sIdx = y * sData.Stride + sx * 4;
                        int oIdx = y * oData.Stride + x * 4;

                        oPtr[oIdx + 0] = sPtr[sIdx + 0];
                        oPtr[oIdx + 1] = sPtr[sIdx + 1];
                        oPtr[oIdx + 2] = sPtr[sIdx + 2];
                        oPtr[oIdx + 3] = sPtr[sIdx + 3];
                    }
                }
            }

            src.UnlockBits(sData);
            depthMap.UnlockBits(dData);
            dst.UnlockBits(oData);
            return dst;
        }

        protected override void OnClosed(EventArgs e)
        {
            captureTimer?.Stop();
            dxCapturer?.Dispose();
            base.OnClosed(e);
        }

        // ==========================
        // Embedded DxScreenCapturer
        // ==========================
        public class DxScreenCapturer : IDisposable
        {
            private Screen captureScreen;

            public void Initialize()
            {
                captureScreen = Screen.PrimaryScreen; // capture the laptop display
            }

            public Bitmap CaptureFrame()
            {
                try
                {
                    Rectangle bounds = captureScreen.Bounds;
                    var bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size);
                    }
                    return bmp;
                }
                catch
                {
                    return null;
                }
            }

            public void Dispose()
            {
                // nothing to dispose for now
            }
        }
    }
}
