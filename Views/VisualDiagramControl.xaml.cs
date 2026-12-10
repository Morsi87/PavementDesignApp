using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PavementDesignApp.Services;
using PavementDesignApp.ViewModels;

namespace PavementDesignApp.Views
{
    public partial class VisualDiagramControl : UserControl
    {
        private MainViewModel? _vm;

        public VisualDiagramControl()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            Loaded += (_, _) => Redraw();
            LocalizationService.Instance.PropertyChanged += (_, _) => Redraw();
            UnitSystemService.Instance.PropertyChanged += (_, _) => Redraw();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_vm != null) _vm.PropertyChanged -= OnVmPropertyChanged;
            _vm = e.NewValue as MainViewModel;
            if (_vm != null) _vm.PropertyChanged += OnVmPropertyChanged;
            Redraw();
        }

        private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(MainViewModel.ActiveSection)
                or nameof(MainViewModel.ShcResult)
                or nameof(MainViewModel.OverlayResult)
                or nameof(MainViewModel.FlexResult)
                or nameof(MainViewModel.RigidResult)
                or nameof(MainViewModel.RigidTypesResult)
                or nameof(MainViewModel.AirportFaaResult)
                or nameof(MainViewModel.PcaResult)
                or nameof(MainViewModel.MepdgResult)
                or nameof(MainViewModel.GeogridResult)
                or nameof(MainViewModel.PaveDesignerResult)
                or nameof(MainViewModel.AcpaToolsResult)
                or nameof(MainViewModel.AxleResult)
                or nameof(MainViewModel.LccaResult)
                or nameof(MainViewModel.Project))
            {
                Redraw();
            }
        }

        public void Redraw()
        {
            MainCanvas.Children.Clear();
            if (_vm == null) return;

            bool ar = LocalizationService.Instance.IsArabic;
            switch (_vm.ActiveSection)
            {
                case ActiveSection.Shc308:
                    DrawFlexibleSchematic(ar, isShc: true);
                    break;
                case ActiveSection.Overlay:
                    DrawOverlaySchematic(ar);
                    break;
                case ActiveSection.Flexible:
                    DrawFlexibleSchematic(ar, isShc: false);
                    break;
                case ActiveSection.Rigid:
                case ActiveSection.PcaRigid:
                case ActiveSection.PaveDesigner:
                    DrawRigidSlabSchematic(ar);
                    break;
                case ActiveSection.RigidTypes:
                    DrawRigidTypesSchematic(ar);
                    break;
                case ActiveSection.Airport:
                    DrawAirportSchematic(ar);
                    break;
                case ActiveSection.MepdgLite:
                    DrawMepdgStrainSchematic(ar);
                    break;
                case ActiveSection.Geogrid:
                    DrawGeogridComparisonSchematic(ar);
                    break;
                case ActiveSection.AxleLoad:
                    DrawAxleLoadSchematic(ar);
                    break;
                case ActiveSection.AcpaTools:
                    DrawEvaporationGaugeSchematic(ar);
                    break;
                case ActiveSection.Lcca:
                    DrawLccaSchematic(ar);
                    break;
                default:
                    if (_vm.ShcResult != null) DrawFlexibleSchematic(ar, isShc: true);
                    else if (_vm.RigidResult != null || _vm.PcaResult != null || _vm.PaveDesignerResult != null) DrawRigidSlabSchematic(ar);
                    else DrawFlexibleSchematic(ar, isShc: false);
                    break;
            }
        }

        // 1. Flexible / SHC 308 Pavement Cross-Section with Wheel Load & Dimension Arrows
        private void DrawFlexibleSchematic(bool ar, bool isShc)
        {
            var shc = _vm!.ShcResult;
            var fl = _vm.FlexResult;

            double acMm = isShc ? (shc?.TotalAcMm ?? 150) : (fl != null ? fl.ACThickness * 25.4 : 115);
            double baseMm = isShc ? (shc?.GranularBaseMm ?? 200) : (fl != null ? fl.BaseThickness * 25.4 : 150);
            double subMm = isShc ? (shc?.SubbaseMm ?? 150) : (fl != null ? fl.SubbaseThickness * 25.4 : 100);
            string binder = shc?.RecommendedBinderPG ?? "PG 76-10";

            DiagramTitle.Text = ar
                ? (isShc ? "المقطع التصميمي — الكود السعودي SHC 308" : "المقطع العرضي للرصف المرن — AASHTO 1993")
                : (isShc ? "SHC 308 FLEXIBLE SECTION SCHEMATIC" : "AASHTO 1993 FLEXIBLE CROSS-SECTION");

            FormulaTitle.Text = ar ? "المعادلة الحاكمة" : "GOVERNING EQUATION";
            FormulaText.Text = "SN = a₁·D₁ + a₂·m₂·D₂ + a₃·m₃·D₃ ≥ SN_req";
            SummaryText.Text = isShc && shc != null
                ? $"AC {shc.TotalAcMm:F0} mm ({binder}) | Base {shc.GranularBaseMm:F0} mm | Subbase {shc.SubbaseMm:F0} mm | SN = {shc.ProvidedSN:F2} ≥ {shc.RequiredSN:F2}"
                : fl != null
                    ? $"AC {fl.ACThickness:F1}\" | Base {fl.BaseThickness:F1}\" | Subbase {fl.SubbaseThickness:F1}\" | SN = {fl.SNProvided:F2} ≥ {fl.RequiredSN:F2}"
                    : (ar ? "اضغط «حساب التصميم» لتحديث السماكات الفعلية." : "Click 'Compute Design' to update exact layer thicknesses.");

            // Draw dual wheel load on top
            DrawWheelLoad(155, 42, "W18");
            DrawWheelLoad(245, 42, "");

            // Load distribution cone (dashed)
            DrawLine(135, 96, 85, 295, Color.FromRgb(239, 68, 68), 1.5, dashed: true);
            DrawLine(265, 96, 315, 295, Color.FromRgb(239, 68, 68), 1.5, dashed: true);

            double x = 55, w = 265, y = 96;

            var u = UnitSystemService.Instance;
            double acH = 52;
            DrawBox(x, y, w, acH, Color.FromRgb(30, 41, 59), Color.FromRgb(15, 23, 42));
            DrawText(x + 12, y + 10, ar ? $"الأسفلت (HMA — {binder})" : $"Asphalt Concrete ({binder})", 11.5, Colors.White, true);
            DrawText(x + 12, y + 28, $"a₁ = 0.44  |  D₁ = {u.FormatLenFromMm(acMm)}", 10, Color.FromRgb(203, 213, 225));
            DrawDimension(x + w + 10, y, y + acH, u.FormatLenShortFromMm(acMm));
            y += acH;

            // Granular Base
            double bH = 66;
            DrawBox(x, y, w, bH, Color.FromRgb(217, 155, 90), Color.FromRgb(120, 53, 15));
            DrawAggregateDots(x, y, w, bH, 16, Color.FromRgb(146, 64, 14));
            DrawText(x + 12, y + 16, ar ? "طبقة الأساس الحصوي (Class A)" : "Granular Base Course", 11.5, Color.FromRgb(30, 27, 24), true);
            DrawText(x + 12, y + 36, $"a₂·m₂ = 0.14  |  D₂ = {u.FormatLenFromMm(baseMm)}", 10, Color.FromRgb(68, 44, 18));
            DrawDimension(x + w + 10, y, y + bH, u.FormatLenShortFromMm(baseMm));
            y += bH;

            // Subbase
            if (subMm > 0)
            {
                double sH = 56;
                DrawBox(x, y, w, sH, Color.FromRgb(243, 226, 169), Color.FromRgb(133, 77, 14));
                DrawText(x + 12, y + 12, ar ? "طبقة ما تحت الأساس (Subbase)" : "Granular Subbase", 11.5, Color.FromRgb(30, 27, 24), true);
                DrawText(x + 12, y + 30, $"a₃·m₃ = 0.11  |  D₃ = {u.FormatLenFromMm(subMm)}", 10, Color.FromRgb(87, 63, 22));
                DrawDimension(x + w + 10, y, y + sH, u.FormatLenShortFromMm(subMm));
                y += sH;
            }

            // Subgrade
            double sgH = 355 - y;
            DrawBox(x, y, w, sgH, Color.FromRgb(148, 82, 46), Color.FromRgb(92, 45, 22));
            DrawText(x + 12, y + sgH / 2 - 10, ar ? "التربة التأسيسية المدموكة (Prepared Subgrade)" : "Prepared Subgrade (Mr / CBR)", 11, Colors.White, true);
        }

        // 2. Rigid / PCA / PavementDesigner Concrete Slab + Dowel Joint Schematic
        private void DrawRigidSlabSchematic(bool ar)
        {
            var pd = _vm!.PaveDesignerResult;
            var pca = _vm.PcaResult;
            var rg = _vm.RigidResult;

            double dIn = pd?.RequiredThicknessIn ?? pca?.SlabThickness ?? rg?.SlabThickness ?? 8.0;
            double dMm = dIn * 25.4;
            double jointM = pd?.MaxJointSpacingM ?? Math.Min(dIn * 24 / 12.0 * 0.3048, 4.5);

            DiagramTitle.Text = ar ? "تفاصيل البلاطة الخرسانية والفواصل (PCC Slab)" : "CONCRETE SLAB & DOWEL JOINT SCHEMATIC";
            FormulaTitle.Text = ar ? "إجهادات Westergaard وتفاصيل الفواصل" : "WESTERGAARD STRESS & JOINT DETAILING";
            FormulaText.Text = "ℓ = [Ec·D³ / (12·(1-μ²)·k)]^0.25   |   L_max ≤ 24·D (≤ 4.5 m)";
            SummaryText.Text = $"PCC D = {dMm:F0} mm ({dIn:F1} in) | Max Joint Spacing = {jointM:F2} m | {pd?.DowelRecommendation ?? "Doweled Contraction Joint"}";

            // Wheel load near joint
            DrawWheelLoad(130, 56, "P (Edge/Joint)");

            double x = 35, y = 110, slabH = 74;
            // Left slab & Right slab with contraction joint at x=200
            DrawBox(x, y, 162, slabH, Color.FromRgb(203, 213, 225), Color.FromRgb(51, 65, 85));
            DrawBox(x + 166, y, 164, slabH, Color.FromRgb(203, 213, 225), Color.FromRgb(51, 65, 85));

            // Saw-cut joint notch (D/3)
            DrawBox(x + 162, y, 4, 24, Color.FromRgb(30, 41, 59), Color.FromRgb(15, 23, 42));
            // Dowel bar across mid-depth
            DrawBox(x + 132, y + slabH / 2 - 4, 64, 8, Color.FromRgb(37, 99, 235), Color.FromRgb(30, 58, 138));
            DrawText(x + 108, y + slabH / 2 + 10, ar ? "قضيب نقل الحمل (Dowel)" : "Dowel Bar @ mid-depth", 9.5, Color.FromRgb(30, 58, 138), true);

            var u = UnitSystemService.Instance;
            DrawText(x + 10, y + 10, ar ? "البلاطة الخرسانية" : "PCC Slab", 11.5, Color.FromRgb(15, 23, 42), true);
            DrawText(x + 10, y + 28, $"D = {u.FormatLenFromMm(dMm)}", 10.5, Color.FromRgb(30, 58, 138), true);
            DrawDimension(x + 336, y, y + slabH, u.FormatLenShortFromMm(dMm));

            // Joint spacing top callout
            DrawLine(x + 164, y - 16, x + 330, y - 16, Color.FromRgb(15, 118, 110), 1.5);
            DrawText(x + 190, y - 34, $"L_max = {u.FormatJointFromM(jointM)}", 10.5, Color.FromRgb(15, 118, 110), true);

            // Subbase
            y += slabH;
            DrawBox(x, y, 330, 48, Color.FromRgb(243, 226, 169), Color.FromRgb(133, 77, 14));
            DrawText(x + 12, y + 16, ar ? "طبقة ما تحت الأساس (Granular / CTB — 150 mm)" : "Granular / CTB Subbase (150 mm)", 11, Color.FromRgb(30, 27, 24), true);

            // Winkler Foundation Springs (k-value)
            y += 48;
            for (int sx = 65; sx <= 335; sx += 45)
                DrawSpring(sx, y, 36, Color.FromRgb(15, 118, 110));

            y += 36;
            DrawBox(x, y, 330, 48, Color.FromRgb(148, 82, 46), Color.FromRgb(92, 45, 22));
            DrawText(x + 12, y + 15, ar ? "التربة التأسيسية (Winkler Foundation k)" : "Subgrade — Winkler Springs (Composite k)", 11, Colors.White, true);
        }

        // 3. MEPDG Lite Critical Strain Schematic (εt at bottom of AC & εc on subgrade)
        private void DrawMepdgStrainSchematic(bool ar)
        {
            var me = _vm!.MepdgResult;
            DiagramTitle.Text = ar ? "مخطط الانفعالات الحرجة — MEPDG Lite" : "MEPDG LITE — CRITICAL STRAIN SCHEMATIC";
            FormulaTitle.Text = ar ? "دوال التحويل (الكلال والتخدد)" : "FATIGUE & RUTTING TRANSFER FUNCTIONS";
            FormulaText.Text = "Nf = 0.0796·C·(εt)^-3.291·(E₁)^-0.854   |   Nd = 1.365e-9·(εc)^-4.477";
            SummaryText.Text = me != null
                ? $"εt = {me.TensileStrainMicro:F1} με (Nf={me.FatigueLifeESAL:F1}M) | εc = {me.CompressiveStrainMicro:F1} με (Nd={me.RuttingLifeESAL:F1}M)"
                : (ar ? "يوضح انفعال الشد أسفل الأسفلت وانفعال الضغط أعلى التربة." : "Shows bottom-up AC tensile strain (εt) & subgrade compressive strain (εc).");

            DrawWheelLoad(200, 38, "P = 40 kN (p)");

            double x = 50, w = 300;
            // AC Layer
            DrawBox(x, 92, w, 62, Color.FromRgb(30, 41, 59), Color.FromRgb(15, 23, 42));
            DrawText(x + 12, 102, "HMA (E₁, h₁)", 11.5, Colors.White, true);

            // Red Tensile Strain Arrows at bottom of AC (← • →)
            DrawLine(155, 144, 245, 144, Color.FromRgb(239, 68, 68), 3);
            DrawText(135, 124, $"←  εt = {(me?.TensileStrainMicro ?? 85):F0} με  →", 11, Color.FromRgb(254, 202, 202), true);

            // Base + Subbase
            DrawBox(x, 154, w, 90, Color.FromRgb(217, 155, 90), Color.FromRgb(120, 53, 15));
            DrawText(x + 12, 186, ar ? "الأساس وما تحت الأساس (E₂, E₃)" : "Unbound Base & Subbase (E₂, E₃)", 11, Color.FromRgb(30, 27, 24), true);

            // Subgrade
            DrawBox(x, 244, w, 96, Color.FromRgb(148, 82, 46), Color.FromRgb(92, 45, 22));
            DrawText(x + 12, 306, "Subgrade (Mr)", 11, Colors.White, true);

            // Blue Compressive Strain Arrows on top of Subgrade (↓)
            DrawLine(200, 248, 200, 286, Color.FromRgb(56, 189, 248), 3.5);
            DrawText(138, 286, $"↓  εc = {(me?.CompressiveStrainMicro ?? 450):F0} με (Rutting)", 11, Color.FromRgb(224, 242, 254), true);
        }

        // 4. NAUE Geogrid Side-by-Side Comparison (Unreinforced vs. Geogrid-Reinforced)
        private void DrawGeogridComparisonSchematic(bool ar)
        {
            var g = _vm!.GeogridResult;
            double h0 = g?.UnpavedUnreinforcedMm ?? 300;
            double hg = g?.UnpavedReinforcedMm ?? 180;

            DiagramTitle.Text = ar ? "مقارنة التوزيع الإجهادي بالجيوجريد" : "GEOGRID LOAD-SPREAD COMPARISON";
            FormulaTitle.Text = ar ? "تأثير التشابك الجانبي (Modified Giroud-Han)" : "LATERAL CONFINEMENT & LOAD SPREAD";
            FormulaText.Text = "Unreinf: α ≈ 29° (Nc=3.14)  vs.  Geogrid: α ≈ 38° (Nc=5.71, J)";
            SummaryText.Text = g != null
                ? $"Paved BCR: -{g.PavedBaseReductionPct:F0}% | Unpaved GH: {h0:F0}→{hg:F0} mm (-{g.UnpavedSavingsPct:F0}%) | FS: {g.SafetyFactorUnreinf:F1}→{g.SafetyFactorReinf:F1}"
                : (ar ? "يقلل الجيوجريد سماكة الأساس بنسبة 25–45% ويضاعف معامل الأمان." : "Geogrid widens load-spread angle, cutting base thickness 25–45%.");

            // Left: Unreinforced
            DrawText(42, 16, ar ? "بدون تسليح (Unreinforced)" : "UNREINFORCED", 11, Color.FromRgb(185, 28, 28), true);
            DrawWheelLoad(105, 38, "P");
            DrawBox(25, 92, 160, 140, Color.FromRgb(217, 155, 90), Color.FromRgb(120, 53, 15));
            DrawLine(90, 92, 55, 232, Color.FromRgb(220, 38, 38), 2, dashed: true);
            DrawLine(120, 92, 155, 232, Color.FromRgb(220, 38, 38), 2, dashed: true);
            DrawText(56, 155, $"h₀ = {h0:F0} mm", 11.5, Color.FromRgb(30, 27, 24), true);
            DrawBox(25, 232, 160, 95, Color.FromRgb(148, 82, 46), Color.FromRgb(92, 45, 22));
            DrawText(52, 268, "α ≈ 29° (High σ)", 10, Colors.White, true);

            // Right: Geogrid-Reinforced
            DrawText(224, 16, ar ? "مسلح بالجيوجريد (Biaxial Geogrid)" : "GEOGRID-REINFORCED", 11, Color.FromRgb(15, 118, 110), true);
            DrawWheelLoad(295, 38, "P");
            DrawBox(215, 92, 160, 92, Color.FromRgb(217, 155, 90), Color.FromRgb(120, 53, 15));
            DrawLine(280, 92, 222, 184, Color.FromRgb(15, 118, 110), 2.2, dashed: true);
            DrawLine(310, 92, 368, 184, Color.FromRgb(15, 118, 110), 2.2, dashed: true);
            DrawText(246, 132, $"hg = {hg:F0} mm", 11.5, Color.FromRgb(30, 27, 24), true);

            // Geogrid layer line (bright teal dashed thick)
            DrawLine(215, 184, 375, 184, Color.FromRgb(20, 184, 166), 5, dashed: true);
            DrawText(235, 190, "Biaxial Geogrid Layer", 10, Color.FromRgb(15, 118, 110), true);

            DrawBox(215, 208, 160, 119, Color.FromRgb(148, 82, 46), Color.FromRgb(92, 45, 22));
            DrawText(240, 258, "α ≈ 38° (Low σ)", 10, Colors.White, true);
        }

        // 5. Mixed-Fleet AxleLoad Truck & 4th-Power Damage Visual
        private void DrawAxleLoadSchematic(bool ar)
        {
            var ax = _vm!.AxleResult;
            DiagramTitle.Text = ar ? "مخطط أحمال المحاور وقانون القوة الرابعة" : "AXLE CONFIGURATION & 4TH-POWER LEF";
            FormulaTitle.Text = ar ? "معامل التكافؤ (AASHTO · EU · LCPC)" : "LOAD EQUIVALENCY FACTOR (LEF)";
            FormulaText.Text = "LEF = f_wheel · (F / F_ref)^n   [80 / 100 / 130 kN]";
            SummaryText.Text = ax != null
                ? $"AASHTO 80kN: {ax.Equivalent80kN_ESAL_Millions:F2}M | EU 100kN: {ax.Equivalent100kN_EU_Millions:F2}M | LCPC 130kN: {ax.Equivalent130kN_LCPC_Millions:F2}M"
                : (ar ? "مضاعفة حمل المحور تزيد الضرر 16 ضعفاً (قانون القوة الرابعة)." : "Doubling an axle load increases pavement damage 16× (4th-power law).");

            // Draw stylized truck silhouette
            DrawBox(55, 65, 195, 76, Color.FromRgb(30, 58, 138), Color.FromRgb(15, 23, 42));
            DrawBox(254, 88, 72, 53, Color.FromRgb(59, 130, 246), Color.FromRgb(30, 58, 138));
            DrawText(105, 95, "20t – 40t Fleet", 12, Colors.White, true);

            // Wheels: Front single + Rear tandem
            DrawCircle(292, 146, 18, Color.FromRgb(30, 41, 59));
            DrawCircle(135, 146, 18, Color.FromRgb(30, 41, 59));
            DrawCircle(90, 146, 18, Color.FromRgb(30, 41, 59));

            // Pavement line
            DrawLine(30, 165, 370, 165, Color.FromRgb(71, 85, 105), 3);

            // Load arrows
            DrawLine(292, 172, 292, 210, Color.FromRgb(239, 68, 68), 2.5);
            DrawText(270, 214, "Front (F₁)", 10, Color.FromRgb(185, 28, 28), true);
            DrawLine(112, 172, 112, 210, Color.FromRgb(239, 68, 68), 2.5);
            DrawText(72, 214, "Rear Single/Tandem (F₂)", 10, Color.FromRgb(185, 28, 28), true);

            // Mini 4th-power bar visual
            DrawText(45, 248, ar ? "مقارنة ضرر المحور (نسبة إلى 80 kN):" : "Relative Damage vs. 80 kN Standard Axle:", 10.5, Color.FromRgb(15, 23, 42), true);
            DrawMiniBar(45, 272, 40, "80 kN (8.2t) → LEF = 1.0", Color.FromRgb(15, 118, 110));
            DrawMiniBar(45, 298, 98, "100 kN (10t) → LEF = 2.4", Color.FromRgb(245, 158, 11));
            DrawMiniBar(45, 324, 240, "128 kN (13t) → LEF = 6.5!", Color.FromRgb(220, 38, 38));
        }

        // 6. ACPA ACI 305R Evaporation Rate Gauge
        private void DrawEvaporationGaugeSchematic(bool ar)
        {
            var a = _vm!.AcpaToolsResult;
            double evap = a?.EvaporationRateKgM2Hr ?? 1.30;
            DiagramTitle.Text = ar ? "مؤشر خطر التبخر والتشقق اللدن (ACI 305R)" : "ACI 305R EVAPORATION RISK GAUGE";
            FormulaTitle.Text = ar ? "معادلة Menzel / ACI 305R" : "MENZEL / ACI 305R FORMULA";
            FormulaText.Text = "E = 5·[(Tc+18)^2.5 - r·(Ta+18)^2.5]·(V+4)·10⁻⁶";
            SummaryText.Text = a != null
                ? $"E = {a.EvaporationRateKgM2Hr:F2} kg/m²/hr ({a.EvaporationRiskLevel}) | Composite k = {a.CompositeKPci:N0} pci"
                : (ar ? "المعدل الآمن أقل من 0.50 وأعلى من 1.00 خطر مرتفع للتشقق اللدن." : "Safe < 0.50 | Moderate 0.50–1.00 | High Risk > 1.00 kg/m²/hr.");

            // Traffic-light horizontal meter bar (0 to 2.0 kg/m2/hr)
            DrawBox(40, 110, 80, 34, Color.FromRgb(16, 185, 129), Color.FromRgb(6, 95, 70));
            DrawText(54, 119, "LOW", 11, Colors.White, true);
            DrawBox(120, 110, 80, 34, Color.FromRgb(245, 158, 11), Color.FromRgb(146, 64, 14));
            DrawText(128, 119, "MODERATE", 10, Colors.White, true);
            DrawBox(200, 110, 160, 34, Color.FromRgb(239, 68, 68), Color.FromRgb(153, 27, 27));
            DrawText(242, 119, "HIGH RISK", 11, Colors.White, true);

            // Scale labels
            DrawText(36, 150, "0.0", 10, Color.FromRgb(71, 85, 105));
            DrawText(110, 150, "0.50", 10, Color.FromRgb(71, 85, 105));
            DrawText(190, 150, "1.00", 10, Color.FromRgb(71, 85, 105));
            DrawText(340, 150, "2.0+", 10, Color.FromRgb(71, 85, 105));

            var u = UnitSystemService.Instance;
            double frac = Math.Clamp(evap / 2.0, 0.0, 1.0);
            double px = 40 + frac * 320;
            DrawLine(px, 82, px, 152, Color.FromRgb(15, 23, 42), 3.5);
            DrawCircle(px, 82, 6, Color.FromRgb(15, 23, 42));
            DrawText(Math.Clamp(px - 52, 20, 260), 54, $"E = {u.FormatEvapFromKg(evap)}", 12.5, Color.FromRgb(15, 23, 42), true);

            // Composite k visual box
            DrawBox(40, 205, 320, 110, Color.FromRgb(248, 250, 252), Color.FromRgb(203, 213, 225));
            DrawText(56, 218, ar ? "تحسين معامل رد فعل التربة k المكافئ:" : "Composite k-Value Enhancement:", 11.5, Color.FromRgb(30, 58, 138), true);
            DrawText(56, 246, $"k_sg = {u.FormatKFromPci(a?.SubgradeKPci ?? 175)}  →  k_comp = {u.FormatKFromPci(a?.CompositeKPci ?? 230)}", 11, Color.FromRgb(15, 118, 110), true);
            DrawText(56, 274, $"Dual: {(a?.CompositeKPci ?? 230):N0} pci  |  {(a?.CompositeKMpaPerM ?? 62.4):F1} MPa/m", 10.5, Color.FromRgb(71, 85, 105));
        }

        // 7. LCCA Cost Breakdown Visual
        private void DrawLccaSchematic(bool ar)
        {
            var lc = _vm!.LccaResult;
            DiagramTitle.Text = ar ? "مقارنة تكلفة دورة الحياة (NPV)" : "LCCA — LIFE-CYCLE NPV COMPARISON";
            FormulaTitle.Text = ar ? "معادلة صافي القيمة الحالية" : "NET PRESENT VALUE (DETERMINISTIC LCCA)";
            FormulaText.Text = "NPV = Initial + Σ Rehab/(1+i)^t + Maint·(P/A) - Salvage/(1+i)^N";
            SummaryText.Text = lc != null
                ? $"Winner: {lc.RecommendedAlternative} (Saves ${lc.NpvSavings:N0} NPV)"
                : (ar ? "يقارن التكلفة الأولية والصيانة والتأهيل بين المرن والصلب." : "Compares initial construction, rehab, maintenance & salvage NPV.");

            double flexNpv = lc?.FlexibleNPV ?? 690000;
            double rigidNpv = lc?.RigidNPV ?? 775000;
            double max = Math.Max(flexNpv, rigidNpv) * 1.15;

            DrawText(45, 70, ar ? "الرصف المرن (Flexible NPV)" : "Flexible Pavement NPV", 11.5, Color.FromRgb(30, 58, 138), true);
            DrawMiniBar(45, 96, flexNpv / max * 290, $"${flexNpv:N0}", Color.FromRgb(59, 130, 246));

            DrawText(45, 160, ar ? "الرصف الصلب (Rigid NPV)" : "Rigid Pavement NPV", 11.5, Color.FromRgb(15, 118, 110), true);
            DrawMiniBar(45, 186, rigidNpv / max * 290, $"${rigidNpv:N0}", Color.FromRgb(20, 184, 166));
        }

        // 8. AASHTO 1993 Mill & Structural Overlay Schematic
        private void DrawOverlaySchematic(bool ar)
        {
            var o = _vm!.OverlayResult;
            var u = UnitSystemService.Instance;
            double olMm = o?.RequiredOverlayMm ?? 80;
            double millMm = o?.MillingDepthMm ?? 50;
            double remAcMm = o?.RemainingExistingAcMm ?? 70;

            DiagramTitle.Text = ar ? "مخطط الكشط وإعادة التأهيل (Mill & Overlay)" : "AASHTO 1993 MILL & OVERLAY SCHEMATIC";
            FormulaTitle.Text = ar ? "معادلة طبقة إعادة التأهيل" : "OVERLAY DEFICIENCY EQUATION";
            FormulaText.Text = "SN_ol = SN_f - SN_eff   |   D_ol = SN_ol / a_ol";
            SummaryText.Text = o != null
                ? $"Mill {u.FormatLenShortFromMm(millMm)} + New HMA {u.FormatLenFromMm(olMm)} | SN_eff={o.ExistingEffectiveSN:F2} → Final {o.FinalProvidedSN:F2} ≥ {o.FutureRequiredSN:F2}"
                : (ar ? "يحسب سماكة الأسفلت الجديدة بعد كشط السطح التالف." : "Calculates new structural HMA overlay after milling damaged surface.");

            DrawWheelLoad(200, 28, "Future W18");
            double x = 50, w = 265, y = 84;

            // New HMA Overlay (vibrant teal/navy)
            DrawBox(x, y, w, 54, Color.FromRgb(15, 118, 110), Color.FromRgb(17, 94, 89));
            DrawText(x + 12, y + 10, ar ? "طبقة أسفلت جديدة (New HMA Overlay)" : "NEW HMA STRUCTURAL OVERLAY", 11, Colors.White, true);
            DrawText(x + 12, y + 29, $"D_ol = {u.FormatLenFromMm(olMm)} (a_ol = 0.44)", 10, Color.FromRgb(204, 251, 241));
            DrawDimension(x + w + 10, y, y + 54, u.FormatLenShortFromMm(olMm));
            y += 54;

            // Milling interface callout line
            DrawLine(x, y, x + w, y, Color.FromRgb(239, 68, 68), 2.5, dashed: true);
            DrawText(x + 12, y + 4, ar ? $"✂ منسوب الكشط ({millMm:F0} مم) + Tack Coat" : $"✂ Milled Surface ({millMm:F0} mm removed) + Tack Coat", 9.5, Color.FromRgb(220, 38, 38), true);
            y += 22;

            // Remaining Existing AC
            DrawBox(x, y, w, 46, Color.FromRgb(71, 85, 105), Color.FromRgb(30, 41, 59));
            DrawText(x + 12, y + 14, ar ? $"الأسفلت القائم المتبقي — {u.FormatLenShortFromMm(remAcMm)}" : $"Remaining Existing AC — {u.FormatLenShortFromMm(remAcMm)}", 10.5, Colors.White, true);
            y += 46;

            // Existing Base + Subbase
            DrawBox(x, y, w, 70, Color.FromRgb(217, 155, 90), Color.FromRgb(120, 53, 15));
            DrawText(x + 12, y + 26, ar ? "الأساس وما تحت الأساس القائم (SN_eff)" : "Existing Granular Base & Subbase", 10.5, Color.FromRgb(30, 27, 24), true);
            y += 70;

            // Subgrade
            DrawBox(x, y, w, 355 - y, Color.FromRgb(148, 82, 46), Color.FromRgb(92, 45, 22));
            DrawText(x + 12, y + 22, "Existing Subgrade (CBR / Mr)", 10.5, Colors.White, true);
        }

        // 9. Rigid Pavement Types (JPCP / JRCP / CRCP / RCC) Schematic
        private void DrawRigidTypesSchematic(bool ar)
        {
            var rt = _vm!.RigidTypesResult;
            var type = rt?.PavementType ?? _vm.Project.RigidTypes.PavementType;
            var u = UnitSystemService.Instance;
            double dMm = rt?.SlabThicknessMm ?? 230;

            DiagramTitle.Text = ar
                ? $"تفاصيل التسليح والفواصل — {type}"
                : $"RIGID TYPE DETAILING — {type}";
            FormulaTitle.Text = type switch
            {
                Models.RigidPavementType.CRCP_ContinuouslyReinforced => "CRCP CRACK SPACING & CONTINUOUS STEEL",
                Models.RigidPavementType.JRCP_JointedReinforced => "JRCP SUBGRADE DRAG STEEL (AASHTO 93)",
                Models.RigidPavementType.RCC_RollerCompacted => "RCC COMPACTED LIFT & AGGREGATE INTERLOCK",
                _ => "JPCP JOINT SPACING, DOWELS & TIE BARS"
            };
            FormulaText.Text = type switch
            {
                Models.RigidPavementType.CRCP_ContinuouslyReinforced => "ρ = 0.60–0.85% | X̄ = 1.1–2.4 m | CW ≤ 0.50 mm",
                Models.RigidPavementType.JRCP_JointedReinforced => "As = (γc · D · L · f) / (2 · fs_allow)",
                Models.RigidPavementType.RCC_RollerCompacted => "Zero-slump RCC | Saw-cut D/4 | 2 lifts if D > 250 mm",
                _ => "L_max ≤ 24·D (≤ 4.5 m) | As_tie = γc·D·L'·f / fs"
            };
            SummaryText.Text = rt != null
                ? $"D = {u.FormatLenFromMm(rt.SlabThicknessMm)} | {rt.LongitudinalSteelSpec}"
                : (ar ? "اختر النوع (JPCP / JRCP / CRCP / RCC) واضغط حساب التصميم." : "Select JPCP, JRCP, CRCP, or RCC and click Compute Design.");

            DrawWheelLoad(145, 42, "W18");
            double x = 35, y = 96, w = 320, slabH = 82;

            if (type == Models.RigidPavementType.CRCP_ContinuouslyReinforced)
            {
                // Continuous slab with tight hairlines & continuous blue longitudinal steel
                DrawBox(x, y, w, slabH, Color.FromRgb(203, 213, 225), Color.FromRgb(51, 65, 85));
                DrawLine(x + 8, y + slabH * 0.42, x + w - 8, y + slabH * 0.42, Color.FromRgb(37, 99, 235), 4);
                // Tight controlled transverse cracks
                for (int cx = 95; cx <= 295; cx += 65)
                    DrawLine(cx, y, cx + 3, y + slabH, Color.FromRgb(100, 116, 139), 1.2, dashed: true);
                DrawText(x + 12, y + 8, "CRCP — Continuous Longitudinal Rebar (No Joints)", 10, Color.FromRgb(30, 58, 138), true);
            }
            else if (type == Models.RigidPavementType.JRCP_JointedReinforced)
            {
                // Two long slabs with dowel + distributed mesh
                DrawBox(x, y, 158, slabH, Color.FromRgb(203, 213, 225), Color.FromRgb(51, 65, 85));
                DrawBox(x + 162, y, 158, slabH, Color.FromRgb(203, 213, 225), Color.FromRgb(51, 65, 85));
                DrawLine(x + 8, y + 26, x + 150, y + 26, Color.FromRgb(15, 118, 110), 2.5, dashed: true);
                DrawLine(x + 170, y + 26, x + w - 8, y + 26, Color.FromRgb(15, 118, 110), 2.5, dashed: true);
                DrawBox(x + 132, y + slabH / 2 - 4, 56, 8, Color.FromRgb(37, 99, 235), Color.FromRgb(30, 58, 138));
                DrawText(x + 12, y + 6, "JRCP — Distributed Steel Mesh + Dowels", 10, Color.FromRgb(15, 118, 110), true);
            }
            else if (type == Models.RigidPavementType.RCC_RollerCompacted)
            {
                // Two compacted lifts if > 250mm, else single lift
                DrawBox(x, y, w, slabH, Color.FromRgb(186, 196, 206), Color.FromRgb(51, 65, 85));
                if (dMm > 250)
                    DrawLine(x, y + slabH / 2, x + w, y + slabH / 2, Color.FromRgb(100, 116, 139), 1.5, dashed: true);
                DrawBox(x + 158, y, 4, 20, Color.FromRgb(30, 41, 59), Color.FromRgb(15, 23, 42));
                DrawText(x + 12, y + 10, dMm > 250 ? "RCC — Two Compacted Lifts (No Dowels)" : "RCC — Single Compacted Lift (No Dowels)", 10, Color.FromRgb(15, 23, 42), true);
            }
            else // JPCP
            {
                DrawBox(x, y, 158, slabH, Color.FromRgb(203, 213, 225), Color.FromRgb(51, 65, 85));
                DrawBox(x + 162, y, 158, slabH, Color.FromRgb(203, 213, 225), Color.FromRgb(51, 65, 85));
                DrawBox(x + 158, y, 4, 26, Color.FromRgb(30, 41, 59), Color.FromRgb(15, 23, 42));
                DrawBox(x + 132, y + slabH / 2 - 4, 56, 8, Color.FromRgb(37, 99, 235), Color.FromRgb(30, 58, 138));
                DrawText(x + 12, y + 10, "JPCP — Plain Panels + Dowels + Tie Bars", 10, Color.FromRgb(15, 23, 42), true);
            }

            DrawDimension(x + w + 8, y, y + slabH, u.FormatLenShortFromMm(dMm));
            y += slabH;
            DrawBox(x, y, w, 46, Color.FromRgb(243, 226, 169), Color.FromRgb(133, 77, 14));
            DrawText(x + 12, y + 15, "Granular / CTB Subbase (150 mm)", 10.5, Color.FromRgb(30, 27, 24), true);
            y += 46;
            for (int sx = 65; sx <= 325; sx += 52) DrawSpring(sx, y, 32, Color.FromRgb(15, 118, 110));
            y += 32;
            DrawBox(x, y, w, 50, Color.FromRgb(148, 82, 46), Color.FromRgb(92, 45, 22));
            DrawText(x + 12, y + 16, "Subgrade Foundation (Composite k)", 10.5, Colors.White, true);
        }

        // 10. Airport Pavement (FAA AC 150/5320-6G) Schematic
        private void DrawAirportSchematic(bool ar)
        {
            var af = _vm!.AirportFaaResult;
            var pType = af?.PavementType ?? _vm.Project.AirportFaa.PavementType;
            var u = UnitSystemService.Instance;

            DiagramTitle.Text = ar
                ? "مقطع رصف المطار — FAA AC 150/5320-6G"
                : "AIRPORT PAVEMENT — FAA AC 150/5320-6G";
            FormulaTitle.Text = ar ? "معيار الضرر التراكمي للمطارات" : "CUMULATIVE DAMAGE FACTOR (20-YR CDF)";
            FormulaText.Text = pType == Models.AirportPavementType.Flexible_P401
                ? "CDF = Σ (n_i / N_i) ≤ 1.0  |  P-401 + P-403 + P-209 + P-154"
                : "CDF ≤ 1.0 (SCI = 80)  |  P-501 PCC + P-306 + P-209";
            SummaryText.Text = af != null
                ? (pType == Models.AirportPavementType.Flexible_P401
                    ? $"Total = {u.FormatLenFromMm(af.TotalFlexibleThicknessMm)} | CDF = {af.CumulativeDamageFactorCDF:F2}"
                    : $"P-501 Slab = {u.FormatLenFromMm(af.SlabP501Mm)} | Joint ≤ {u.FormatJointFromM(af.MaxJointSpacingM)} | CDF = {af.CumulativeDamageFactorCDF:F2}")
                : (ar ? "اختر الطائرة التصميمية ونوع الرصف ثم اضغط حساب التصميم." : "Select design aircraft & pavement type, then click Compute Design.");

            // Dual-wheel aircraft landing gear on top
            DrawWheelLoad(155, 36, "Aircraft Gear");
            DrawWheelLoad(235, 36, "");

            double x = 45, w = 270, y = 90;
            if (pType == Models.AirportPavementType.Flexible_P401)
            {
                double p401 = af?.SurfaceP401Mm ?? 130;
                double p403 = af?.StabilizedBaseP403Mm ?? 130;
                double p209 = af?.CrushedBaseP209Mm ?? 210;
                double p154 = af?.SubbaseP154Mm ?? 300;

                DrawBox(x, y, w, 40, Color.FromRgb(30, 41, 59), Color.FromRgb(15, 23, 42));
                DrawText(x + 10, y + 12, $"P-401 HMA Surface — {u.FormatLenShortFromMm(p401)}", 10.5, Colors.White, true);
                DrawDimension(x + w + 8, y, y + 40, u.FormatLenShortFromMm(p401));
                y += 40;

                if (p403 > 0)
                {
                    DrawBox(x, y, w, 40, Color.FromRgb(51, 65, 85), Color.FromRgb(15, 23, 42));
                    DrawText(x + 10, y + 12, $"P-403 Stabilized Base — {u.FormatLenShortFromMm(p403)}", 10.5, Colors.White, true);
                    DrawDimension(x + w + 8, y, y + 40, u.FormatLenShortFromMm(p403));
                    y += 40;
                }

                DrawBox(x, y, w, 52, Color.FromRgb(217, 155, 90), Color.FromRgb(120, 53, 15));
                DrawText(x + 10, y + 18, $"P-209 Crushed Base — {u.FormatLenShortFromMm(p209)}", 10.5, Color.FromRgb(30, 27, 24), true);
                DrawDimension(x + w + 8, y, y + 52, u.FormatLenShortFromMm(p209));
                y += 52;

                DrawBox(x, y, w, 62, Color.FromRgb(243, 226, 169), Color.FromRgb(133, 77, 14));
                DrawText(x + 10, y + 22, $"P-154 Subbase — {u.FormatLenShortFromMm(p154)}", 10.5, Color.FromRgb(30, 27, 24), true);
                DrawDimension(x + w + 8, y, y + 62, u.FormatLenShortFromMm(p154));
                y += 62;
            }
            else
            {
                double p501 = af?.SlabP501Mm ?? 380;
                double p306 = af?.StabilizedSubbaseP306Mm ?? 150;
                double p209 = af?.RigidSubbaseP209Mm ?? 150;

                DrawBox(x, y, w, 86, Color.FromRgb(203, 213, 225), Color.FromRgb(51, 65, 85));
                DrawText(x + 10, y + 32, $"P-501 PCC Slab — {u.FormatLenFromMm(p501)}", 10.5, Color.FromRgb(15, 23, 42), true);
                DrawDimension(x + w + 8, y, y + 86, u.FormatLenShortFromMm(p501));
                y += 86;

                if (p306 > 0)
                {
                    DrawBox(x, y, w, 44, Color.FromRgb(148, 163, 184), Color.FromRgb(51, 65, 85));
                    DrawText(x + 10, y + 14, $"P-306 Econocrete — {u.FormatLenShortFromMm(p306)}", 10.5, Color.FromRgb(15, 23, 42), true);
                    y += 44;
                }

                DrawBox(x, y, w, 46, Color.FromRgb(243, 226, 169), Color.FromRgb(133, 77, 14));
                DrawText(x + 10, y + 15, $"P-209 Subbase — {u.FormatLenShortFromMm(p209)}", 10.5, Color.FromRgb(30, 27, 24), true);
                y += 46;
            }

            DrawBox(x, y, w, 355 - y, Color.FromRgb(148, 82, 46), Color.FromRgb(92, 45, 22));
            DrawText(x + 10, y + 18, $"Runway Subgrade (E = 1500·CBR)", 10.5, Colors.White, true);
        }

        // ===== Drawing Helpers =====
        private void DrawBox(double x, double y, double w, double h, Color fill, Color stroke)
        {
            var rect = new Rectangle { Width = Math.Max(w, 1), Height = Math.Max(h, 1), Fill = new SolidColorBrush(fill), Stroke = new SolidColorBrush(stroke), StrokeThickness = 1.2 };
            Canvas.SetLeft(rect, x);
            Canvas.SetTop(rect, y);
            MainCanvas.Children.Add(rect);
        }

        private void DrawCircle(double cx, double cy, double r, Color fill)
        {
            var el = new Ellipse { Width = r * 2, Height = r * 2, Fill = new SolidColorBrush(fill), Stroke = Brushes.White, StrokeThickness = 1.5 };
            Canvas.SetLeft(el, cx - r);
            Canvas.SetTop(el, cy - r);
            MainCanvas.Children.Add(el);
        }

        private void DrawLine(double x1, double y1, double x2, double y2, Color color, double thickness, bool dashed = false)
        {
            var line = new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = new SolidColorBrush(color), StrokeThickness = thickness };
            if (dashed) line.StrokeDashArray = new DoubleCollection { 4, 3 };
            MainCanvas.Children.Add(line);
        }

        private void DrawText(double x, double y, string text, double size, Color color, bool bold = false)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = size,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = new SolidColorBrush(color)
            };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            MainCanvas.Children.Add(tb);
        }

        private void DrawWheelLoad(double cx, double topY, string label)
        {
            DrawBox(cx - 18, topY, 36, 26, Color.FromRgb(30, 41, 59), Color.FromRgb(15, 23, 42));
            DrawLine(cx, topY + 28, cx, topY + 50, Color.FromRgb(220, 38, 38), 2.5);
            // Arrowhead
            DrawLine(cx - 5, topY + 44, cx, topY + 51, Color.FromRgb(220, 38, 38), 2.5);
            DrawLine(cx + 5, topY + 44, cx, topY + 51, Color.FromRgb(220, 38, 38), 2.5);
            if (!string.IsNullOrEmpty(label))
                DrawText(cx - 14, topY - 18, label, 10.5, Color.FromRgb(185, 28, 28), true);
        }

        private void DrawDimension(double x, double y1, double y2, string label)
        {
            var col = Color.FromRgb(71, 85, 105);
            DrawLine(x, y1, x, y2, col, 1.2);
            DrawLine(x - 4, y1, x + 4, y1, col, 1.2);
            DrawLine(x - 4, y2, x + 4, y2, col, 1.2);
            DrawText(x + 5, (y1 + y2) / 2 - 7, label, 10, Color.FromRgb(30, 41, 59), true);
        }

        private void DrawSpring(double cx, double topY, double height, Color color)
        {
            var poly = new Polyline { Stroke = new SolidColorBrush(color), StrokeThickness = 1.6 };
            poly.Points.Add(new Point(cx, topY));
            double step = height / 6.0;
            for (int i = 1; i <= 5; i++)
                poly.Points.Add(new Point(cx + (i % 2 == 0 ? -7 : 7), topY + i * step));
            poly.Points.Add(new Point(cx, topY + height));
            MainCanvas.Children.Add(poly);
        }

        private void DrawAggregateDots(double x, double y, double w, double h, int count, Color color)
        {
            var brush = new SolidColorBrush(color);
            for (int i = 0; i < count; i++)
            {
                double dx = x + 12 + (i * 37) % Math.Max((int)(w - 24), 10);
                double dy = y + 8 + (i * 19) % Math.Max((int)(h - 16), 8);
                var dot = new Ellipse { Width = 3.5, Height = 3.5, Fill = brush, Opacity = 0.45 };
                Canvas.SetLeft(dot, dx);
                Canvas.SetTop(dot, dy);
                MainCanvas.Children.Add(dot);
            }
        }

        private void DrawMiniBar(double x, double y, double width, string label, Color fill)
        {
            DrawBox(x, y, Math.Max(width, 16), 20, fill, fill);
            DrawText(x + Math.Max(width, 16) + 8, y + 2, label, 10, Color.FromRgb(30, 41, 59), true);
        }
    }
}
