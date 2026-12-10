using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PavementDesignApp.Models;

namespace PavementDesignApp.Views
{
    public partial class ResultsView : UserControl
    {
        public ResultsView() => InitializeComponent();

        private void UserControl_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            DrawFlexibleSection();
            DrawRigidSection();
        }

        private void DrawFlexibleSection()
        {
            if (FindName("FlexCanvas") is not Canvas canvas) return;
            canvas.Children.Clear();

            if (DataContext is not FlexibleResult r) return;

            double totalThickness = r.ACThickness + r.BaseThickness + r.SubbaseThickness;
            double scale = 160.0 / Math.Max(totalThickness, 10); // canvas height 180, margin 10 each side
            double startY = 170;
            double centerX = 300;
            double halfWidth = 200;

            // Subbase
            if (r.SubbaseThickness > 0)
            {
                DrawLayer(canvas, centerX, halfWidth, startY, r.SubbaseThickness * scale,
                    Colors.LightGoldenrodYellow, "Subbase", r.SubbaseThickness);
                startY -= r.SubbaseThickness * scale;
            }
            // Base
            DrawLayer(canvas, centerX, halfWidth, startY, r.BaseThickness * scale,
                Colors.SandyBrown, "Base", r.BaseThickness);
            startY -= r.BaseThickness * scale;
            // AC
            DrawLayer(canvas, centerX, halfWidth, startY, r.ACThickness * scale,
                Colors.DarkSlateGray, "Asphalt Concrete", r.ACThickness);

            // Subgrade
            DrawLayer(canvas, centerX, halfWidth, startY - 30, 30,
                Colors.Sienna, "Subgrade", -1);
        }

        private void DrawRigidSection()
        {
            if (FindName("RigidCanvas") is not Canvas canvas) return;
            canvas.Children.Clear();

            if (DataContext is not RigidResult r) return;

            double slabThickness = r.SlabThickness;
            double scale = 140.0 / Math.Max(slabThickness + 12, 14); // canvas height 160
            double startY = 150;
            double centerX = 300;
            double halfWidth = 200;

            // Slab
            DrawLayer(canvas, centerX, halfWidth, startY, slabThickness * scale,
                Colors.LightSlateGray, "PCC Slab", r.SlabThickness);

            // Subbase (optional, show nominal 6")
            double subbaseY = startY - slabThickness * scale;
            DrawLayer(canvas, centerX, halfWidth, subbaseY, 30,
                Colors.LightGoldenrodYellow, "Subbase (nominal)", -1);

            // Subgrade
            DrawLayer(canvas, centerX, halfWidth, subbaseY - 30, 30,
                Colors.Sienna, "Subgrade", -1);
        }

        private void DrawLayer(Canvas canvas, double centerX, double halfWidth, double bottomY, double height,
            Color fillColor, string label, double thickness)
        {
            double topY = bottomY - height;
            var rect = new Rectangle
            {
                Width = halfWidth * 2,
                Height = height,
                Fill = new SolidColorBrush(fillColor),
                Stroke = new SolidColorBrush(Colors.Black),
                StrokeThickness = 1
            };
            Canvas.SetLeft(rect, centerX - halfWidth);
            Canvas.SetTop(rect, topY);
            canvas.Children.Add(rect);

            var text = new TextBlock
            {
                Text = thickness > 0 ? $"{label} — {thickness:F1} in" : label,
                FontSize = 11,
                FontWeight = FontWeights.Medium,
                Foreground = Brushes.Black
            };
            Canvas.SetLeft(text, centerX - halfWidth + 8);
            Canvas.SetTop(text, topY + Math.Max(2, height / 2 - 8));
            canvas.Children.Add(text);
        }
    }
}
