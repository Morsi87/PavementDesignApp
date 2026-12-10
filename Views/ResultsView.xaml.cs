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
            Services.UnitSystemService.Instance.PropertyChanged += (_, _) => RedrawAll();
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
            if (e.PropertyName is nameof(MainViewModel.ShcResult)
                or nameof(MainViewModel.FlexResult)
                or nameof(MainViewModel.RigidResult)
                or nameof(MainViewModel.Project)
                or nameof(MainViewModel.IsResults))
            {
                RedrawAll();
            }
        }

        private void RedrawAll()
        {
            DrawShcSection(_vm?.ShcResult);
            DrawFlexibleSection(_vm?.FlexResult);
            DrawRigidSection(_vm?.RigidResult);
        }

        private void DrawShcSection(Shc308Result? r)
        {
            ShcCanvas.Children.Clear();
            if (r == null) return;

            double totalMm = r.TotalAcMm + r.GranularBaseMm + r.SubbaseMm;
            double scale = 140.0 / Math.Max(totalMm, 200.0);
            double y = 14.0, cx = 300.0, hw = 220.0;

            double acH = Math.Max(r.TotalAcMm * scale, 26.0);
            string acLbl = r.BituminousBaseMm > 0
                ? $"HMA ({r.WearingCourseMm:F0}mm Wear + {r.BituminousBaseMm:F0}mm Base) — {r.TotalAcMm:F0} mm ({r.TotalAcIn:F1} in)"
                : $"HMA Wearing Course — {r.TotalAcMm:F0} mm ({r.TotalAcIn:F1} in)";
            DrawLayer(ShcCanvas, cx, hw, y, acH, Color.FromRgb(55, 65, 81), Brushes.White, acLbl, -1);
            y += acH;

            double baseH = Math.Max(r.GranularBaseMm * scale, 26.0);
            DrawLayer(ShcCanvas, cx, hw, y, baseH, Color.FromRgb(217, 160, 102), Brushes.Black,
                $"Granular Base — {r.GranularBaseMm:F0} mm ({r.GranularBaseIn:F1} in)", -1);
            y += baseH;

            if (r.SubbaseMm > 0)
            {
                double subH = Math.Max(r.SubbaseMm * scale, 24.0);
                DrawLayer(ShcCanvas, cx, hw, y, subH, Color.FromRgb(240, 224, 160), Brushes.Black,
                    $"Granular Subbase — {r.SubbaseMm:F0} mm ({r.SubbaseIn:F1} in)", -1);
                y += subH;
            }

            double sgH = Math.Max(28.0, 186.0 - y);
            DrawLayer(ShcCanvas, cx, hw, y, sgH, Color.FromRgb(160, 82, 45), Brushes.White,
                $"Prepared Subgrade (Mr = {r.SubgradeMrPsi:N0} psi | {r.RecommendedBinderPG})", -1);
        }

        private void DrawFlexibleSection(FlexibleResult? r)
        {
            FlexCanvas.Children.Clear();
            if (r == null) return;

            double totalThickness = r.ACThickness + r.BaseThickness + r.SubbaseThickness;
            double availableHeight = 140.0;
            double scale = availableHeight / Math.Max(totalThickness, 8.0);

            double currentY = 14.0;
            double centerX = 300.0;
            double halfWidth = 220.0;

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
                Stroke = new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                StrokeThickness = 1.2
            };
            Canvas.SetLeft(rect, centerX - halfWidth);
            Canvas.SetTop(rect, topY);
            canvas.Children.Add(rect);

            var u = Services.UnitSystemService.Instance;
            var text = new TextBlock
            {
                Text = thickness > 0 ? $"{label} — {u.FormatLenFromIn(thickness)}" : label,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = textBrush
            };
            Canvas.SetLeft(text, centerX - halfWidth + 14);
            Canvas.SetTop(text, topY + Math.Max(3, height / 2 - 8));
            canvas.Children.Add(text);

            // Right-side dimension line & ticks
            if (thickness > 0)
            {
                double dimX = centerX + halfWidth + 10;
                var dimBrush = new SolidColorBrush(Color.FromRgb(71, 85, 105));
                canvas.Children.Add(new Line { X1 = dimX, Y1 = topY, X2 = dimX, Y2 = topY + height, Stroke = dimBrush, StrokeThickness = 1.2 });
                canvas.Children.Add(new Line { X1 = dimX - 4, Y1 = topY, X2 = dimX + 4, Y2 = topY, Stroke = dimBrush, StrokeThickness = 1.2 });
                canvas.Children.Add(new Line { X1 = dimX - 4, Y1 = topY + height, X2 = dimX + 4, Y2 = topY + height, Stroke = dimBrush, StrokeThickness = 1.2 });
                var dimText = new TextBlock { Text = u.FormatLenShortFromIn(thickness), FontSize = 10.5, FontWeight = FontWeights.Bold, Foreground = dimBrush };
                Canvas.SetLeft(dimText, dimX + 6);
                Canvas.SetTop(dimText, topY + Math.Max(2, height / 2 - 7));
                canvas.Children.Add(dimText);
            }
        }
    }
}
