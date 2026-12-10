using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PavementDesignApp.Models;
using PavementDesignApp.ViewModels;

namespace PavementDesignApp.Views
{
    public partial class ResultsView : UserControl
    {
        private MainViewModel? _vm;

        public ResultsView()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            Loaded += (_, _) => RedrawAll();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_vm != null) _vm.PropertyChanged -= OnViewModelPropertyChanged;
            _vm = e.NewValue as MainViewModel;
            if (_vm != null) _vm.PropertyChanged += OnViewModelPropertyChanged;
            RedrawAll();
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(MainViewModel.FlexResult)
                or nameof(MainViewModel.RigidResult)
                or nameof(MainViewModel.Project)
                or nameof(MainViewModel.IsResults))
            {
                RedrawAll();
            }
        }

        private void RedrawAll()
        {
            DrawFlexibleSection(_vm?.FlexResult);
            DrawRigidSection(_vm?.RigidResult);
        }

        private void DrawFlexibleSection(FlexibleResult? r)
        {
            FlexCanvas.Children.Clear();
            if (r == null) return;

            double totalThickness = r.ACThickness + r.BaseThickness + r.SubbaseThickness;
            double availableHeight = 140.0; // leave 32px for subgrade + 28px top/bottom margin
            double scale = availableHeight / Math.Max(totalThickness, 8.0);

            double currentY = 14.0;
            double centerX = 300.0;
            double halfWidth = 220.0;

            // Top to bottom: Asphalt Concrete -> Base -> Subbase -> Subgrade
            double acH = Math.Max(r.ACThickness * scale, 24.0);
            DrawLayer(FlexCanvas, centerX, halfWidth, currentY, acH,
                Color.FromRgb(55, 65, 81), Brushes.White, "Asphalt Concrete", r.ACThickness);
            currentY += acH;

            double baseH = Math.Max(r.BaseThickness * scale, 24.0);
            DrawLayer(FlexCanvas, centerX, halfWidth, currentY, baseH,
                Color.FromRgb(217, 160, 102), Brushes.Black, "Granular Base", r.BaseThickness);
            currentY += baseH;

            if (r.SubbaseThickness > 0)
            {
                double subbaseH = Math.Max(r.SubbaseThickness * scale, 24.0);
                DrawLayer(FlexCanvas, centerX, halfWidth, currentY, subbaseH,
                    Color.FromRgb(240, 224, 160), Brushes.Black, "Granular Subbase", r.SubbaseThickness);
                currentY += subbaseH;
            }

            double subgradeH = Math.Max(28.0, 186.0 - currentY);
            DrawLayer(FlexCanvas, centerX, halfWidth, currentY, subgradeH,
                Color.FromRgb(160, 82, 45), Brushes.White, $"Subgrade (Mr = {r.ResilientModulusUsed:N0} psi)", -1);
        }

        private void DrawRigidSection(RigidResult? r)
        {
            RigidCanvas.Children.Clear();
            if (r == null) return;

            double slabThickness = r.SlabThickness;
            double scale = 84.0 / Math.Max(slabThickness, 6.0);

            double currentY = 14.0;
            double centerX = 300.0;
            double halfWidth = 220.0;

            // Top to bottom: PCC Slab -> Subbase -> Subgrade
            double slabH = Math.Clamp(slabThickness * scale, 36.0, 90.0);
            DrawLayer(RigidCanvas, centerX, halfWidth, currentY, slabH,
                Color.FromRgb(176, 190, 197), Brushes.Black, "PCC Slab", r.SlabThickness);
            currentY += slabH;

            double subbaseH = 30.0;
            DrawLayer(RigidCanvas, centerX, halfWidth, currentY, subbaseH,
                Color.FromRgb(240, 224, 160), Brushes.Black, "Subbase (nominal)", -1);
            currentY += subbaseH;

            double subgradeH = Math.Max(30.0, 166.0 - currentY);
            DrawLayer(RigidCanvas, centerX, halfWidth, currentY, subgradeH,
                Color.FromRgb(160, 82, 45), Brushes.White, $"Subgrade (k = {r.KEffective:N0} pci)", -1);
        }

        private static void DrawLayer(Canvas canvas, double centerX, double halfWidth, double topY, double height,
            Color fillColor, Brush textBrush, string label, double thickness)
        {
            var rect = new Rectangle
            {
                Width = halfWidth * 2,
                Height = height,
                Fill = new SolidColorBrush(fillColor),
                Stroke = new SolidColorBrush(Color.FromRgb(40, 40, 40)),
                StrokeThickness = 1
            };
            Canvas.SetLeft(rect, centerX - halfWidth);
            Canvas.SetTop(rect, topY);
            canvas.Children.Add(rect);

            var text = new TextBlock
            {
                Text = thickness > 0 ? $"{label} — {thickness:F1} in" : label,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = textBrush
            };
            Canvas.SetLeft(text, centerX - halfWidth + 12);
            Canvas.SetTop(text, topY + Math.Max(3, height / 2 - 8));
            canvas.Children.Add(text);
        }
    }
}
