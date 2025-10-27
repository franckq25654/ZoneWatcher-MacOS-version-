using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ZoneWatcher
{
    public partial class OverlayWindow : Window
    {
        public OverlayWindow()
        {
            InitializeComponent();
            IsHitTestVisible = false;
        }

        public void ShowZone(System.Drawing.Rectangle rect)
        {
            Dispatcher.Invoke(() =>
            {
                Left = rect.X;
                Top = rect.Y;
                Width = rect.Width;
                Height = rect.Height;

                // forcer le rectangle à s’adapter à la fenêtre
                BorderRect.Width = rect.Width;
                BorderRect.Height = rect.Height;

                Show();
                Activate();
                Topmost = true;
            });
        }

        public void HideZone()
        {
            Dispatcher.Invoke(Hide);
        }
    }
}
