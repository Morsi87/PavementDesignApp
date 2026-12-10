using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PavementDesignApp.Engine;
using PavementDesignApp.Models;
using PavementDesignApp.ViewModels;

namespace PavementDesignApp.Views
{
    public partial class ChartsView : UserControl
    {
        private MainViewModel? _vm;

        public ChartsView()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            Loaded += (_, _) => RedrawCharts();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_vm != null) _vm.PropertyChanged -= OnVmPropertyChanged;
            _vm = e.NewValue as MainViewModel;
            if (_vm != null) _vm.PropertyChanged += OnVmPropertyChanged;
            RedrawCharts();
        }

        private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(MainViewModel.IsCharts)
                or nameof(MainViewModel.FlexResult)
                or nameof(MainViewModel.RigidResult)
                or nameof(MainViewModel.LccaResult)
                or nameof(MainViewModel.Project))
            {
                RedrawCharts();
            }
        }

        private void RefreshCharts_Click(object sender, RoutedEventArgs e) => RedrawCharts();

        private void RedrawCharts()
        {
            if (_vm == null) return;
            DrawFlexCurve(_vm.Project);
            DrawRigidCurve(_vm.Project);
            DrawLccaBars(_vm.Project);
        }

        private void DrawFlexCurve(PavementProject project)
        {
            FlexChartCanvas.Children.Clear();
            var inp = project.Flexible;
            project.Traffic.ComputeESAL();

            double mr = inp.ResilientModulus > 0 ? inp.ResilientModulus : Math.Max(1500.0 * inp.SubgradeCBR, 1500.0);
            double zr = Aashto93.ZrFromReliability(inp.Reliability);
            double dPsi = Math.Max(inp.InitialServiceability - inp.TerminalServiceability, 0.1);

            double[] esals = { 0.1, 0.25, 0.5, 1.0, 2.5, 5.0, 10.0, 25.0, 50.0 };
            var pts = new List<(double xVal, double yVal)>();
            double maxSn = 6.0;
            foreach (double w in esals)
            {
                double sn = Aashto93.SolveSN(w, zr, inp.StandardDeviation, dPsi, mr);
                pts.Add((Math.Log10(w), sn));
                if (sn > maxSn) maxSn = Math.Ceiling(sn);
            }

            const double left = 64, right = 710, top = 16, bottom = 186;
            DrawAxes(FlexChartCanvas, left, top, right, bottom, "W18 (Million ESAL, log)", "Required SN",
                0, maxSn, 5,
                new[] { ("0.1M", Math.Log10(0.1)), ("1M", 0.0), ("5M", Math.Log10(5.0)), ("10M", 1.0), ("50M", Math.Log10(50.0)) },
                Math.Log10(0.1), Math.Log10(50.0));

            double minX = Math.Log10(0.1), maxX = Math.Log10(50.0);
            var poly = new Polyline
            {
                Stroke = new SolidColorBrush(Color.FromRgb(63, 81, 181)),
                StrokeThickness = 2.5
            };
            foreach (var (xv, yv) in pts)
            {
                double px = left + (xv - minX) / (maxX - minX) * (right - left);
                double py = bottom - (yv / maxSn) * (bottom - top);
                poly.Points.Add(new Point(px, py));
                AddDot(FlexChartCanvas, px, py, 3.5, Color.FromRgb(63, 81, 181));
            }
            FlexChartCanvas.Children.Add(poly);

            // Highlight current project W18
            double curW = Math.Clamp(project.Traffic.DesignESAL, 0.1, 50.0);
            double curSn = Aashto93.SolveSN(curW, zr, inp.StandardDeviation, dPsi, mr);
            double cx = left + (Math.Log10(curW) - minX) / (maxX - minX) * (right - left);
            double cy = bottom - (curSn / maxSn) * (bottom - top);
            AddDot(FlexChartCanvas, cx, cy, 6.0, Color.FromRgb(0, 150, 136));
            AddLabel(FlexChartCanvas, cx + 8, Math.Max(top + 2, cy - 14), $"Current: W18={project.Traffic.DesignESAL:F2}M → SN={curSn:F2}",
                Color.FromRgb(0, 121, 107), FontWeights.SemiBold);
        }

        private void DrawRigidCurve(PavementProject project)
        {
            RigidChartCanvas.Children.Clear();
            var inp = project.Rigid;
            project.Traffic.ComputeESAL();

            double[] kVals = { 50, 100, 150, 200, 300, 400, 500 };
            var pts = new List<(double kVal, double dVal)>();
            double maxD = 14.0;
            foreach (double kv in kVals)
            {
                var copy = new RigidInputs
                {
                    ModulusRupture = inp.ModulusRupture,
                    ConcreteModulus = inp.ConcreteModulus,
                    PoissonRatio = inp.PoissonRatio,
                    CompositeK = kv,
                    LoadSafetyFactor = inp.LoadSafetyFactor,
                    LoadTransferCoeff = inp.LoadTransferCoeff,
                    DrainageCoeff = inp.DrainageCoeff,
                    Reliability = inp.Reliability,
                    StandardDeviation = inp.StandardDeviation,
                    InitialServiceability = inp.InitialServiceability,
                    TerminalServiceability = inp.TerminalServiceability
                };
                var res = Aashto93.DesignRigid(copy, project.Traffic);
                pts.Add((kv, res.SlabThickness));
                if (res.SlabThickness > maxD) maxD = Math.Ceiling(res.SlabThickness + 1);
            }

            const double left = 64, right = 710, top = 16, bottom = 186;
            DrawAxes(RigidChartCanvas, left, top, right, bottom, "Effective Subgrade k (pci)", "Slab D (in)",
                0, maxD, 5,
                new[] { ("50", 50.0), ("150", 150.0), ("250", 250.0), ("350", 350.0), ("500", 500.0) },
                50.0, 500.0);

            var poly = new Polyline
            {
                Stroke = new SolidColorBrush(Color.FromRgb(0, 121, 107)),
                StrokeThickness = 2.5
            };
            foreach (var (kv, dv) in pts)
            {
                double px = left + (kv - 50.0) / 450.0 * (right - left);
                double py = bottom - (dv / maxD) * (bottom - top);
                poly.Points.Add(new Point(px, py));
                AddDot(RigidChartCanvas, px, py, 3.5, Color.FromRgb(0, 121, 107));
            }
            RigidChartCanvas.Children.Add(poly);

            double curK = Math.Clamp(inp.CompositeK > 0 ? inp.CompositeK : 150, 50, 500);
            var curRes = Aashto93.DesignRigid(inp, project.Traffic);
            double cx = left + (curK - 50.0) / 450.0 * (right - left);
            double cy = bottom - (curRes.SlabThickness / maxD) * (bottom - top);
            AddDot(RigidChartCanvas, cx, cy, 6.0, Color.FromRgb(233, 30, 99));
            AddLabel(RigidChartCanvas, Math.Min(cx + 8, right - 180), Math.Max(top + 2, cy - 16),
                $"Current: k={curK:N0} → D={curRes.SlabThickness:F1} in",
                Color.FromRgb(194, 24, 91), FontWeights.SemiBold);
        }

        private void DrawLccaBars(PavementProject project)
        {
            LccaChartCanvas.Children.Clear();
            var lc = project.LccaResult ?? LccaEngine.Evaluate(project);

            double maxCost = Math.Max(Math.Max(lc.FlexibleNPV, lc.RigidNPV), Math.Max(lc.FlexibleInitialCost, lc.RigidInitialCost));
            maxCost = Math.Max(maxCost * 1.15, 10000);

            const double left = 140, right = 680;
            var bars = new (string Label, double Value, Color Color)[]
            {
                ("Flexible Initial", lc.FlexibleInitialCost, Color.FromRgb(92, 107, 192)),
                ("Flexible Total NPV", lc.FlexibleNPV, Color.FromRgb(48, 63, 159)),
                ("Rigid Initial", lc.RigidInitialCost, Color.FromRgb(38, 166, 154)),
                ("Rigid Total NPV", lc.RigidNPV, Color.FromRgb(0, 105, 92))
            };

            double y = 16;
            const double barH = 28;
            const double gap = 14;
            foreach (var b in bars)
            {
                AddLabel(LccaChartCanvas, 12, y + 6, b.Label, Color.FromRgb(55, 65, 81), FontWeights.Medium);
                double w = Math.Max((b.Value / maxCost) * (right - left), 4);
                var rect = new Rectangle
                {
                    Width = w,
                    Height = barH,
                    RadiusX = 4,
                    RadiusY = 4,
                    Fill = new SolidColorBrush(b.Color)
                };
                Canvas.SetLeft(rect, left);
                Canvas.SetTop(rect, y);
                LccaChartCanvas.Children.Add(rect);

                AddLabel(LccaChartCanvas, left + w + 8, y + 6, $"${b.Value:N0}", Color.FromRgb(31, 41, 55), FontWeights.SemiBold);
                y += barH + gap;
            }

            AddLabel(LccaChartCanvas, left, y + 4,
                $"Lowest Life-Cycle Cost: {lc.RecommendedAlternative} (saves ${lc.NpvSavings:N0} NPV)",
                Color.FromRgb(0, 121, 107), FontWeights.Bold);
        }

        private static void DrawAxes(Canvas canvas, double left, double top, double right, double bottom,
            string xTitle, string yTitle, double minY, double maxY, int yTicks,
            (string Label, double Val)[] xTicks, double minX, double maxX)
        {
            var gridBrush = new SolidColorBrush(Color.FromRgb(229, 231, 235));
            var axisBrush = new SolidColorBrush(Color.FromRgb(107, 114, 128));

            for (int i = 0; i <= yTicks; i++)
            {
                double frac = (double)i / yTicks;
                double py = bottom - frac * (bottom - top);
                double val = minY + frac * (maxY - minY);
                canvas.Children.Add(new Line { X1 = left, Y1 = py, X2 = right, Y2 = py, Stroke = gridBrush, StrokeThickness = 1 });
                AddLabel(canvas, 24, py - 7, $"{val:F1}", Color.FromRgb(107, 114, 128), FontWeights.Normal);
            }

            foreach (var (lbl, val) in xTicks)
            {
                double px = left + (val - minX) / (maxX - minX) * (right - left);
                canvas.Children.Add(new Line { X1 = px, Y1 = top, X2 = px, Y2 = bottom, Stroke = gridBrush, StrokeThickness = 1 });
                AddLabel(canvas, px - 12, bottom + 6, lbl, Color.FromRgb(107, 114, 128), FontWeights.Normal);
            }

            canvas.Children.Add(new Line { X1 = left, Y1 = top, X2 = left, Y2 = bottom, Stroke = axisBrush, StrokeThickness = 1.2 });
            canvas.Children.Add(new Line { X1 = left, Y1 = bottom, X2 = right, Y2 = bottom, Stroke = axisBrush, StrokeThickness = 1.2 });

            AddLabel(canvas, (left + right) / 2 - 60, bottom + 24, xTitle, Color.FromRgb(55, 65, 81), FontWeights.SemiBold);
            AddLabel(canvas, 4, top - 2, yTitle, Color.FromRgb(55, 65, 81), FontWeights.SemiBold);
        }

        private static void AddDot(Canvas canvas, double cx, double cy, double r, Color color)
        {
            var dot = new Ellipse { Width = r * 2, Height = r * 2, Fill = new SolidColorBrush(color) };
            Canvas.SetLeft(dot, cx - r);
            Canvas.SetTop(dot, cy - r);
            canvas.Children.Add(dot);
        }

        private static void AddLabel(Canvas canvas, double x, double y, string text, Color color, FontWeight weight)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 11,
                FontWeight = weight,
                Foreground = new SolidColorBrush(color)
            };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            canvas.Children.Add(tb);
        }
    }
}
