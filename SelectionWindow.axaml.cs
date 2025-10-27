using System;
using System.Drawing;
using System.Windows;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Controls;
using Rectangle = System.Drawing.Rectangle;

namespace ZoneWatcher
{
    public partial class SelectionWindow : Window
    {
        private System.Windows.Point start;
        private bool dragging = false;

        public Rectangle SelectionRect { get; private set; }
        public System.Drawing.Rectangle? Selection { get; private set; }

        public SelectionWindow()
        {
            InitializeComponent();
            Cursor = System.Windows.Input.Cursors.Cross;
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            start = e.GetPosition(this);
            dragging = true;
            RectVisual.Visibility = Visibility.Visible;
            Canvas.SetLeft(RectVisual, start.X);
            Canvas.SetTop(RectVisual, start.Y);
            RectVisual.Width = 0;
            RectVisual.Height = 0;
        }

        private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!dragging) return;
            var p = e.GetPosition(this);
            double x = Math.Min(start.X, p.X);
            double y = Math.Min(start.Y, p.Y);
            double w = Math.Abs(p.X - start.X);
            double h = Math.Abs(p.Y - start.Y);
            Canvas.SetLeft(RectVisual, x);
            Canvas.SetTop(RectVisual, y);
            RectVisual.Width = w;
            RectVisual.Height = h;
        }

        private void Window_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!dragging) return;
            dragging = false;
            var left = Canvas.GetLeft(RectVisual);
            var top = Canvas.GetTop(RectVisual);
            var w = RectVisual.Width;
            var h = RectVisual.Height;
            if (w < 5 || h < 5)
            {
                DialogResult = false;
                Close();
                return;
            }
            // convert to screen coordinates
            var topLeft = PointToScreen(new System.Windows.Point(left, top));
            Selection = new System.Drawing.Rectangle((int)topLeft.X, (int)topLeft.Y, (int)w, (int)h);
            DialogResult = true;
            Close();
        }

        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                DialogResult = false;
                Close();
            }
        }
    }
}
