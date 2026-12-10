using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using PavementDesignApp.Models;

namespace PavementDesignApp.Services;

/// <summary>
/// Exports formal Review-and-Approval Pavement Design Submittal Reports in Arabic (RTL) or English (LTR),
/// showing step-by-step calculation methodology, equations, SVG cross-section diagrams, and sign-off block.
/// PDF export uses Microsoft Edge headless print-to-PDF (full Arabic &amp; SVG support) with a pure-C# PDF fallback.
/// </summary>
public static class ReportExporter
{
    public static void ExportHtml(PavementProject project, string path, bool? isArabic = null)
    {
        bool ar = isArabic ?? LocalizationService.Instance.IsArabic;
        string html = BuildSubmittalHtml(project, ar);
        File.WriteAllText(path, html, Encoding.UTF8);
    }

    public static void ExportPdf(PavementProject project, string path, bool? isArabic = null)
    {
        bool ar = isArabic ?? LocalizationService.Instance.IsArabic;
        string html = BuildSubmittalHtml(project, ar);

        string? edgePath = FindEdgeExecutable();
        if (edgePath != null)
        {
            string tempHtml = Path.Combine(Path.GetTempPath(), $"pvd_report_{Guid.NewGuid():N}.html");
            try
            {
                File.WriteAllText(tempHtml, html, Encoding.UTF8);
                string fileUri = new Uri(tempHtml).AbsoluteUri;
                var psi = new ProcessStartInfo
                {
                    FileName = edgePath,
                    Arguments = $"--headless=new --disable-gpu --no-pdf-header-footer --print-to-pdf=\"{path}\" \"{fileUri}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                using var proc = Process.Start(psi);
                proc?.WaitForExit(20000);
                if (File.Exists(path) && new FileInfo(path).Length > 500)
                    return;
            }
            catch
            {
                // Fall back to pure-C# ASCII PDF writer below
            }
            finally
            {
                try { if (File.Exists(tempHtml)) File.Delete(tempHtml); } catch { }
            }
        }

        // Pure-C# fallback (English ASCII)
        var lines = BuildFallbackPdfLines(project);
        File.WriteAllBytes(path, GenerateSimplePdf(project.ProjectName, lines));
    }

    private static string? FindEdgeExecutable()
    {
        string[] candidates =
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Microsoft\Edge\Application\msedge.exe")
        };
        return candidates.FirstOrDefault(File.Exists);
    }

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");

    private static string BuildSubmittalHtml(PavementProject p, bool ar)
    {
        p.Traffic.ComputeESAL();
        string dir = ar ? "rtl" : "ltr";
        string lang = ar ? "ar" : "en";
        string align = ar ? "right" : "left";

        var sb = new StringBuilder();
        sb.AppendLine($"<!DOCTYPE html><html lang='{lang}' dir='{dir}'><head><meta charset='utf-8'>");
        sb.AppendLine($"<title>{E(p.ProjectName)} — {(ar ? "تقرير تصميم الرصف" : "Pavement Design Submittal Report")}</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("@page{size:A4;margin:16mm 14mm;}");
        sb.AppendLine($"body{{font-family:'Segoe UI','Tahoma','Arial',sans-serif;color:#1f2937;line-height:1.6;margin:0;padding:24px;text-align:{align};}}");
        sb.AppendLine(".cover{border:2px solid #1e3a8a;border-radius:8px;padding:28px;margin-bottom:24px;background:linear-gradient(135deg,#f8fafc 0%,#eef2ff 100%);page-break-after:always;}");
        sb.AppendLine(".cover-tag{color:#0f766e;font-weight:700;font-size:13px;letter-spacing:0.5px;margin-bottom:8px;}");
        sb.AppendLine(".cover h1{color:#1e3a8a;font-size:26px;margin:0 0 8px 0;}");
        sb.AppendLine(".cover h3{color:#475569;font-weight:500;margin:0 0 24px 0;font-size:15px;}");
        sb.AppendLine("h2{color:#1e3a8a;border-bottom:2px solid #1e3a8a;padding-bottom:6px;margin-top:26px;font-size:18px;page-break-after:avoid;}");
        sb.AppendLine("h3{color:#0f766e;margin-top:16px;font-size:14px;page-break-after:avoid;}");
        sb.AppendLine("table{border-collapse:collapse;width:100%;margin:10px 0 16px 0;font-size:13px;}");
        sb.AppendLine($"th,td{{border:1px solid #cbd5e1;padding:7px 10px;text-align:{align};}}");
        sb.AppendLine("th{background:#f1f5f9;font-weight:600;color:#0f172a;}");
        sb.AppendLine(".eq-box{background:#f8fafc;border:1px solid #cbd5e1;border-inline-start:4px solid #1e3a8a;padding:10px 14px;margin:10px 0;font-family:'Cambria Math','Consolas',monospace;font-size:12.5px;direction:ltr;text-align:left;}");
        sb.AppendLine(".step-list{margin:8px 0 14px 0;padding-inline-start:20px;font-size:13px;}");
        sb.AppendLine(".step-list li{margin-bottom:5px;}");
        sb.AppendLine(".badge-pass{color:#065f46;background:#d1fae5;padding:2px 10px;border-radius:4px;font-weight:700;display:inline-block;}");
        sb.AppendLine(".badge-fail{color:#991b1b;background:#fee2e2;padding:2px 10px;border-radius:4px;font-weight:700;display:inline-block;}");
        sb.AppendLine(".svg-wrap{text-align:center;margin:12px 0;padding:10px;border:1px solid #e2e8f0;border-radius:6px;background:#ffffff;}");
        sb.AppendLine(".signoff{margin-top:28px;page-break-inside:avoid;}");
        sb.AppendLine(".signoff td{height:42px;vertical-align:bottom;}");
        sb.AppendLine("</style></head><body>");

        // ===== COVER SHEET =====
        sb.AppendLine("<div class='cover'>");
        sb.AppendLine($"<div class='cover-tag'>{(ar ? "تقرير التصميم الإنشائي لطبقات الرصف — للاعتماد والمراجعة" : "PAVEMENT STRUCTURAL DESIGN REPORT — FOR REVIEW & APPROVAL")}</div>");
        sb.AppendLine($"<h1>{E(p.ProjectName)}</h1>");
        sb.AppendLine($"<h3>{(ar ? "تصميم طبقات الرصف وفق الكود السعودي للطرق (SHC 308) ودليل AASHTO 1993 والتحليل الميكانيكي التجريبي" : "Pavement Layer Design per Saudi Highway Code (SHC 308), AASHTO 1993 Guide, PCA & Mechanistic-Empirical Verification")}</h3>");

        sb.AppendLine("<table>");
        sb.AppendLine($"<tr><th style='width:32%'>{(ar ? "الجهة المعتمدة" : "Approving Authority")}</th><td>{E(p.ApprovingAuthority)}</td></tr>");
        sb.AppendLine($"<tr><th>{(ar ? "الموقع / المدينة" : "Location / City")}</th><td>{E(p.Location)}</td></tr>");
        sb.AppendLine($"<tr><th>{(ar ? "المنطقة المناخية ودرجة البيتومين" : "Climate Region & PG Binder")}</th><td>{E(p.Shc308.Region)}</td></tr>");
        sb.AppendLine($"<tr><th>{(ar ? "رقم الوثيقة" : "Document / Submittal No.")}</th><td>{E(p.DocumentNo)}</td></tr>");
        sb.AppendLine($"<tr><th>{(ar ? "إعداد المهندس" : "Designed By")}</th><td>{E(string.IsNullOrWhiteSpace(p.Designer) ? "—" : p.Designer)}</td></tr>");
        sb.AppendLine($"<tr><th>{(ar ? "مراجعة" : "Reviewed By")}</th><td>{E(string.IsNullOrWhiteSpace(p.Reviewer) ? "—" : p.Reviewer)}</td></tr>");
        sb.AppendLine($"<tr><th>{(ar ? "التاريخ" : "Date")}</th><td>{p.DateCreated:yyyy-MM-dd}</td></tr>");
        sb.AppendLine($"<tr><th>{(ar ? "نظام الوحدات" : "Unit System")}</th><td>{E(UnitSystemService.Instance.SystemDisplayName)} ({(ar ? "مع عرض مزدوج متري/إمبراطوري" : "with Dual SI/US Reference")})</td></tr>");
        sb.AppendLine($"<tr><th>{(ar ? "الأكواد والمراجع المعتمدة" : "Design Codes & Standards")}</th><td>SHC 308 (Saudi Highway Code — Pavement Design) · AASHTO 1993 Guide · PCA (1984) · ACI 330 · NAUE · Asphalt Institute MS-1 / MEPDG</td></tr>");
        sb.AppendLine("</table>");
        sb.AppendLine("</div>");

        // ===== SECTION 1: TRAFFIC & AXLE LOADING =====
        sb.AppendLine($"<h2>{(ar ? "1. تحليل المرور وحساب الأحمال المحورية المكافئة (ESAL — W18)" : "1. Traffic Analysis & Equivalent Single Axle Load (ESAL — W18) Derivation")}</h2>");
        sb.AppendLine("<div class='eq-box'>");
        sb.AppendLine("LEF = (L / L_ref)^4   [L_ref = 8.16 t (18 kip) Single Axle; 15.1 t (33.2 kip) Tandem Axle]<br/>");
        sb.AppendLine("GF = ((1 + g)^n - 1) / g<br/>");
        sb.AppendLine("W18 = Annual Trucks × GF × D_D × D_L × Truck Factor");
        sb.AppendLine("</div>");

        sb.AppendLine("<table>");
        sb.AppendLine($"<tr><th>{(ar ? "حجم الشاحنات السنوي" : "Annual Truck Volume")}</th><th>{(ar ? "العمر التصميمي" : "Design Period")}</th><th>{(ar ? "معدل النمو" : "Growth Rate")}</th><th>{(ar ? "التوزيع الاتجاهي / الحارة" : "Dir / Lane Factor")}</th><th>{(ar ? "معامل الشاحنة (TF)" : "Truck Factor (LEF)")}</th><th>{(ar ? "الحمل التصميمي W18" : "Design ESAL (W18)")}</th></tr>");
        sb.AppendLine($"<tr><td>{p.Traffic.AnnualTruckVolume:N0} /yr</td><td>{p.Traffic.DesignPeriodYears} yrs</td><td>{p.Traffic.GrowthRate:F2}%</td><td>{p.Traffic.DirectionalDistribution:F0}% / {p.Traffic.LaneDistribution:F0}%</td><td>{p.Traffic.TruckFactor:F3}</td><td><strong>{p.Traffic.DesignESAL:F3} M ESAL</strong></td></tr>");
        sb.AppendLine("</table>");

        // ===== MIXED-FLEET AXLELOAD BREAKDOWN (IF COMPUTED) =====
        if (p.AxleLoadResult is { } ax && ax.ItemsSnapshot.Count > 0)
        {
            sb.AppendLine($"<h3>{(ar ? "جدول تحليل الأسطول المختلط وأحمال المحاور (AxleLoad — AASHTO / EU / LCPC)" : "Mixed-Fleet Axle Load Distribution (NAUE AxleLoad Methodology)")}</h3>");
            sb.AppendLine("<table>");
            sb.AppendLine($"<tr><th>{(ar ? "المركبة / المحور" : "Vehicle / Axle")}</th><th>{(ar ? "النوع" : "Config")}</th><th>{(ar ? "العجلات" : "Wheels")}</th><th>{(ar ? "الحمل (kN)" : "Load (kN)")}</th><th>{(ar ? "المرور (N)" : "Passes (N)")}</th><th>LEF</th><th>{(ar ? "المرور المكافئ" : "Equiv. Passes")}</th></tr>");
            foreach (var it in ax.ItemsSnapshot)
            {
                sb.AppendLine($"<tr><td>{E(it.Description)}</td><td>{it.AxleConfig}</td><td>{it.WheelConfig}</td><td>{it.AxleLoadKn:F1} ({it.AxleLoadTons:F1}t)</td><td>{it.Passes:N0}</td><td>{it.LEF:F3}</td><td><strong>{it.EquivalentPasses:N0}</strong></td></tr>");
            }
            sb.AppendLine("</table>");
            sb.AppendLine($"<p><strong>{(ar ? "إجمالي المرور المكافئ:" : "Cross-Standard Equivalent Passes:")}</strong> AASHTO 80 kN = <strong>{ax.Equivalent80kN_ESAL_Millions:F3} M ESAL</strong> | EU 100 kN = <strong>{ax.Equivalent100kN_EU_Millions:F3} M</strong> | LCPC 130 kN = <strong>{ax.Equivalent130kN_LCPC_Millions:F3} M</strong></p>");
        }

        // ===== SECTION 2: SHC 308 DUAL-METHOD (IF COMPUTED) =====
        if (p.Shc308Result is { } shc)
        {
            sb.AppendLine($"<h2>{(ar ? "2. التصميم وفق الكود السعودي SHC 308 (الطريقة التجريبية + التحقق الميكانيكي)" : "2. SHC 308 Dual-Method Design (Empirical AASHTO 1993 + Mechanistic-Empirical Check)")}</h2>");
            sb.AppendLine($"<h3>{(ar ? "أ. خطوات حساب الأحمال ومعامل التكافؤ (LEF)" : "A. Axle-Load Equivalency & Traffic Steps")}</h3>");
            sb.AppendLine("<ol class='step-list'>");
            sb.AppendLine(ar
                ? $"<li><strong>نوع المركبة التصميمية:</strong> {E(p.Shc308.VehiclePreset)} — المحور الأمامي {p.Shc308.FrontAxleTons:F1} طن (LEF = {shc.FrontAxleLEF:F3})، المحور الخلفي {p.Shc308.RearAxleTons:F1} طن ({(p.Shc308.RearIsTandem ? "ترادفي" : "مفرد")}، LEF = {shc.RearAxleLEF:F3}) ← <strong>معامل الشاحنة TF = {shc.TruckFactor:F3} ESAL/شاحنة</strong>.</li>"
                : $"<li><strong>Design Vehicle:</strong> {E(p.Shc308.VehiclePreset)} — Front {p.Shc308.FrontAxleTons:F1}t single (LEF = {shc.FrontAxleLEF:F3}), Rear {p.Shc308.RearAxleTons:F1}t {(p.Shc308.RearIsTandem ? "tandem" : "single")} (LEF = {shc.RearAxleLEF:F3}) → <strong>Truck Factor TF = {shc.TruckFactor:F3} ESAL/truck</strong>.</li>");
            sb.AppendLine(ar
                ? $"<li><strong>حساب W18 التراكمي:</strong> ADTT = {p.Shc308.ADTT:N0} شاحنة/يوم، معامل النمو GF = {shc.GrowthFactor:F2} لمدة {p.Shc308.DesignPeriodYears} سنة ← <strong>W18 = {shc.DesignESAL:F3} مليون ESAL</strong>.</li>"
                : $"<li><strong>Cumulative Design W18:</strong> ADTT = {p.Shc308.ADTT:N0} trucks/day, Growth Factor GF = {shc.GrowthFactor:F2} over {p.Shc308.DesignPeriodYears} yrs → <strong>W18 = {shc.DesignESAL:F3} M ESAL</strong>.</li>");
            sb.AppendLine(ar
                ? $"<li><strong>معامل مرونة التربة التأسيسية (Mr):</strong> من قيمة CBR = {p.Shc308.SubgradeCBR:F1}% ← <strong>Mr = {shc.SubgradeMrPsi:N0} psi</strong>، ومعامل البيتومين الموصى به وفق مناخ المنطقة: <strong>{E(shc.RecommendedBinderPG)}</strong>.</li>"
                : $"<li><strong>Subgrade Resilient Modulus (Mr):</strong> From soaked CBR = {p.Shc308.SubgradeCBR:F1}% → <strong>Mr = {shc.SubgradeMrPsi:N0} psi</strong>; SHC 308 recommended PG binder: <strong>{E(shc.RecommendedBinderPG)}</strong>.</li>");
            sb.AppendLine(ar
                ? $"<li><strong>حساب الرقم الإنشائي (SN) وتوزيع الطبقات:</strong> الرقم الإنشائي المطلوب <strong>SN_req = {shc.RequiredSN:F2}</strong> ← بعد التقريب المتري وتطبيق الحدود الدنيا لكود SHC 308 يصبح الرقم الإنشائي الموفر <strong>SN_prov = {shc.ProvidedSN:F2}</strong>.</li>"
                : $"<li><strong>Structural Number & Layer Thicknesses:</strong> Required <strong>SN_req = {shc.RequiredSN:F2}</strong> → applying SHC 308 metric rounding and minimum layer catalogue yields <strong>SN_prov = {shc.ProvidedSN:F2}</strong>.</li>");
            sb.AppendLine("</ol>");

            sb.AppendLine("<div class='eq-box'>");
            sb.AppendLine($"SN_provided = a1·D1 + a2·m2·D2 + a3·m3·D3 = 0.44×({shc.TotalAcIn:F2}\") + 0.14×({shc.GranularBaseIn:F2}\") + 0.11×({shc.SubbaseIn:F2}\") = {shc.ProvidedSN:F2} >= {shc.RequiredSN:F2}");
            sb.AppendLine("</div>");

            sb.AppendLine("<table>");
            sb.AppendLine($"<tr><th>{(ar ? "الطبقة" : "Pavement Layer")}</th><th>{(ar ? "السماكة (مم)" : "Thickness (mm)")}</th><th>{(ar ? "السماكة (بوصة)" : "Thickness (in)")}</th><th>{(ar ? "المواصفة / المعامل" : "Specification / Coefficient")}</th></tr>");
            sb.AppendLine($"<tr><td>{(ar ? "الطبقة السطحية الأسفلتية (Wearing Course)" : "HMA Wearing Course")}</td><td><strong>{shc.WearingCourseMm:F0} mm</strong></td><td>{shc.WearingCourseMm / 25.4:F2} in</td><td>{E(shc.RecommendedBinderPG)}, a₁ = 0.44</td></tr>");
            if (shc.BituminousBaseMm > 0)
                sb.AppendLine($"<tr><td>{(ar ? "طبقة الأساس الأسفلتية (Bituminous Base)" : "HMA Bituminous Base Course")}</td><td><strong>{shc.BituminousBaseMm:F0} mm</strong></td><td>{shc.BituminousBaseMm / 25.4:F2} in</td><td>{E(shc.RecommendedBinderPG)}, a₁ = 0.44</td></tr>");
            sb.AppendLine($"<tr><td>{(ar ? "طبقة الأساس الحصوي (Granular Base Class A)" : "Granular Aggregate Base (Class A)")}</td><td><strong>{shc.GranularBaseMm:F0} mm</strong></td><td>{shc.GranularBaseIn:F2} in</td><td>CBR ≥ 80%, a₂ = 0.14, m₂ = 1.00</td></tr>");
            sb.AppendLine($"<tr><td>{(ar ? "طبقة ما تحت الأساس (Granular Subbase)" : "Granular Subbase")}</td><td><strong>{(shc.SubbaseMm > 0 ? $"{shc.SubbaseMm:F0} mm" : (ar ? "غير مطلوبة" : "Not Required"))}</strong></td><td>{shc.SubbaseIn:F2} in</td><td>CBR ≥ 30%, a₃ = 0.11, m₃ = 1.00</td></tr>");
            sb.AppendLine("</table>");

            // Embedded SVG Cross-Section
            sb.AppendLine(BuildFlexibleSvg(shc.TotalAcMm, shc.GranularBaseMm, shc.SubbaseMm, $"CBR = {p.Shc308.SubgradeCBR:F1}% (Mr = {shc.SubgradeMrPsi:N0} psi)", ar));

            // Mechanistic-Empirical Check Table
            sb.AppendLine($"<h3>{(ar ? "ب. التحقق الميكانيكي التجريبي (MEPDG Lite Multi-Layer Elastic)" : "B. Mechanistic-Empirical Verification (MEPDG Lite)")}</h3>");
            string meBadge = shc.MechanisticPass ? "<span class='badge-pass'>PASS</span>" : "<span class='badge-fail'>FAIL</span>";
            sb.AppendLine("<table>");
            sb.AppendLine($"<tr><th>{(ar ? "انفعال الشد أسفل الأسفلت εt" : "AC Tensile Strain εt")}</th><th>{(ar ? "انفعال الضغط على التربة εc" : "Subgrade Strain εc")}</th><th>{(ar ? "عمر الكلال Nf" : "Fatigue Life Nf")}</th><th>{(ar ? "عمر التخدد Nd" : "Rutting Life Nd")}</th><th>{(ar ? "التخدد المتوقع" : "Predicted Rutting")}</th><th>{(ar ? "التشقق الكلالي" : "Fatigue Cracking")}</th><th>{(ar ? "الحالة" : "Status")}</th></tr>");
            sb.AppendLine($"<tr><td>{shc.TensileStrainMicro:F1} με</td><td>{shc.CompressiveStrainMicro:F1} με</td><td>{shc.FatigueLifeESAL:F2} M</td><td>{shc.RuttingLifeESAL:F2} M</td><td>{shc.PredictedRuttingMm:F1} mm</td><td>{shc.PredictedCrackingPct:F1}%</td><td>{meBadge}</td></tr>");
            sb.AppendLine("</table>");
        }

        // ===== SECTION 3: AASHTO 1993 FLEXIBLE (IF COMPUTED) =====
        if (p.FlexibleResult is { } fl)
        {
            sb.AppendLine($"<h2>{(ar ? "3. تصميم الرصف المرن — طريقة AASHTO 1993 التفصيلية" : "3. AASHTO 1993 Flexible Pavement Layer Derivation")}</h2>");
            sb.AppendLine("<div class='eq-box'>");
            sb.AppendLine("log10(W18) = Zr·So + 9.36·log10(SN+1) - 0.20 + log10(ΔPSI/2.7) / (0.40 + 1094/(SN+1)^5.19) + 2.32·log10(Mr) - 8.07");
            sb.AppendLine("</div>");
            sb.AppendLine("<ol class='step-list'>");
            sb.AppendLine(ar
                ? $"<li><strong>المدخلات:</strong> M_r = {fl.ResilientModulusUsed:N0} psi، الموثوقية R = {p.Flexible.Reliability:F0}% (Z_r = {fl.Zr:F3})، S_o = {p.Flexible.StandardDeviation:F2}، ΔPSI = {fl.DeltaPSI:F1}.</li>"
                : $"<li><strong>Design Inputs:</strong> Mr = {fl.ResilientModulusUsed:N0} psi, Reliability R = {p.Flexible.Reliability:F0}% (Zr = {fl.Zr:F3}), So = {p.Flexible.StandardDeviation:F2}, ΔPSI = {fl.DeltaPSI:F1}.</li>");
            sb.AppendLine(ar
                ? $"<li><strong>الأرقام الإنشائية للطبقات:</strong> SN1 (فوق الأساس) = {fl.SN1:F2} ← D1 = {fl.ACThickness:F1} in ({fl.ACThickness * 25.4:F0} mm) | SN2 (فوق ما تحت الأساس) = {fl.SN2:F2} ← D2 = {fl.BaseThickness:F1} in ({fl.BaseThickness * 25.4:F0} mm) | SN3 (فوق التربة) = {fl.SN3:F2} ← D3 = {fl.SubbaseThickness:F1} in ({fl.SubbaseThickness * 25.4:F0} mm).</li>"
                : $"<li><strong>Layer-by-Layer SN Derivation:</strong> SN1 = {fl.SN1:F2} → AC D1 = {fl.ACThickness:F1} in ({fl.ACThickness * 25.4:F0} mm) | SN2 = {fl.SN2:F2} → Base D2 = {fl.BaseThickness:F1} in ({fl.BaseThickness * 25.4:F0} mm) | SN3 = {fl.SN3:F2} → Subbase D3 = {fl.SubbaseThickness:F1} in ({fl.SubbaseThickness * 25.4:F0} mm).</li>");
            sb.AppendLine(ar
                ? $"<li><strong>التحقق:</strong> SN_provided = {fl.SNProvided:F2} ≥ SN_required = {fl.RequiredSN:F2}، القدرة الاستيعابية = {fl.PredictedESAL:F3} مليون ESAL.</li>"
                : $"<li><strong>Verification:</strong> SN_provided = {fl.SNProvided:F2} ≥ SN_required = {fl.RequiredSN:F2}; Capacity = {fl.PredictedESAL:F3} M ESAL.</li>");
            sb.AppendLine("</ol>");
            sb.AppendLine(BuildFlexibleSvg(fl.ACThickness * 25.4, fl.BaseThickness * 25.4, fl.SubbaseThickness * 25.4, $"Mr = {fl.ResilientModulusUsed:N0} psi", ar));
        }

        // ===== SECTION 4: RIGID PAVEMENT (AASHTO 93 & PCA) =====
        if (p.RigidResult is { } rg)
        {
            sb.AppendLine($"<h2>{(ar ? "4. تصميم الرصف الصلب — طريقة AASHTO 1993" : "4. AASHTO 1993 Rigid Pavement Slab Design")}</h2>");
            sb.AppendLine("<div class='eq-box'>");
            sb.AppendLine("log10(W18) = Zr·So + 7.35·log10(D+1) - 0.06 + log10(ΔPSI/3.0)/(1 + 1.624e7/(D+1)^8.46) + (4.22 - 0.32·pt)·log10[Sc'·Cd·(D^0.75 - 1.132) / (215.63·J·(D^0.75 - 18.42/(Ec/k)^0.25))]");
            sb.AppendLine("</div>");
            sb.AppendLine("<table>");
            sb.AppendLine($"<tr><th>{(ar ? "سماكة البلاطة الخرسانية D" : "PCC Slab Thickness D")}</th><th>{(ar ? "معامل رد فعل التربة k" : "Effective k")}</th><th>{(ar ? "معامل الكسر Sc'" : "Modulus of Rupture Sc'")}</th><th>{(ar ? "معامل نقل الحمل J" : "Load Transfer J")}</th><th>{(ar ? "الحمل W18×Jsf" : "Design W18×Jsf")}</th><th>{(ar ? "القدرة الاستيعابية" : "Capacity")}</th></tr>");
            sb.AppendLine($"<tr><td><strong>{rg.SlabThickness * 25.4:F0} mm ({rg.SlabThickness:F1} in)</strong></td><td>{rg.KEffective:N0} pci</td><td>{p.Rigid.ModulusRupture:N0} psi</td><td>{p.Rigid.LoadTransferCoeff:F1}</td><td>{rg.DesignESAL:F3} M</td><td>{rg.PredictedESAL:F3} M</td></tr>");
            sb.AppendLine("</table>");
            sb.AppendLine(BuildRigidSvg(rg.SlabThickness * 25.4, $"k = {rg.KEffective:N0} pci", ar));
        }

        if (p.PcaRigidResult is { } pca)
        {
            sb.AppendLine($"<h2>{(ar ? "5. تصميم الرصف الصلب — طريقة PCA / StreetPave وإجهادات Westergaard" : "5. PCA / StreetPave Rigid Design & Westergaard Stress Checks")}</h2>");
            sb.AppendLine("<table>");
            sb.AppendLine($"<tr><th>{(ar ? "سماكة البلاطة D" : "Slab Thickness D")}</th><th>{(ar ? "نصف قطر الصلابة ℓ" : "Radius ℓ")}</th><th>{(ar ? "إجهادات Westergaard (داخلي / حافة / ركن)" : "Westergaard Stresses (Int / Edge / Corner)")}</th><th>{(ar ? "ضرر الكلال" : "Fatigue Damage")}</th><th>{(ar ? "ضرر التآكل" : "Erosion Damage")}</th><th>{(ar ? "المعيار الحاكم" : "Governing")}</th></tr>");
            sb.AppendLine($"<tr><td><strong>{pca.SlabThickness * 25.4:F0} mm ({pca.SlabThickness:F1} in)</strong></td><td>{pca.RadiusOfRelativeStiffness:F1} in</td><td>{pca.WestergaardInteriorStress:F0} / {pca.WestergaardEdgeStress:F0} / {pca.WestergaardCornerStress:F0} psi</td><td>{pca.FatigueDamagePercent:F1}%</td><td>{pca.ErosionDamagePercent:F1}%</td><td>{E(pca.GoverningCriterion)}</td></tr>");
            sb.AppendLine("</table>");
        }

        if (p.MepdgLiteResult is { } me)
        {
            sb.AppendLine($"<h2>{(ar ? "6. التحليل الميكانيكي المرن — MEPDG Lite" : "6. MEPDG Lite Layered Elastic Verification")}</h2>");
            string badge = me.MeetsCriteria ? "<span class='badge-pass'>PASS</span>" : "<span class='badge-fail'>FAIL</span>";
            sb.AppendLine("<table>");
            sb.AppendLine($"<tr><th>{(ar ? "القطاع (أسفلت / أساس / ما تحت)" : "Section (AC/Base/Sub)")}</th><th>εt (με)</th><th>εc (με)</th><th>Nf (M)</th><th>Nd (M)</th><th>{(ar ? "التشقق %" : "Cracking %")}</th><th>{(ar ? "التخدد" : "Rutting")}</th><th>{(ar ? "الحالة" : "Status")}</th></tr>");
            sb.AppendLine($"<tr><td>{me.ACThickness * 25.4:F0} / {me.BaseThickness * 25.4:F0} / {me.SubbaseThickness * 25.4:F0} mm</td><td>{me.TensileStrainMicro:F1}</td><td>{me.CompressiveStrainMicro:F1}</td><td>{me.FatigueLifeESAL:F2}</td><td>{me.RuttingLifeESAL:F2}</td><td>{me.PredictedFatigueCrackingPct:F1}%</td><td>{me.PredictedTotalRuttingIn * 25.4:F1} mm</td><td>{badge}</td></tr>");
            sb.AppendLine("</table>");
        }

        if (p.LccaResult is { } lc)
        {
            sb.AppendLine($"<h2>{(ar ? "7. تحليل تكلفة دورة الحياة (LCCA — FHWA RealCost)" : "7. Life-Cycle Cost Analysis (LCCA — FHWA RealCost)")}</h2>");
            sb.AppendLine("<table>");
            sb.AppendLine($"<tr><th>{(ar ? "البديل" : "Alternative")}</th><th>{(ar ? "التكلفة الأولية" : "Initial Cost")}</th><th>{(ar ? "القيمة الحالية للتأهيل" : "Rehab PV")}</th><th>{(ar ? "القيمة الحالية للصيانة" : "Maint PV")}</th><th>{(ar ? "القيمة المتبقية" : "Salvage PV")}</th><th>{(ar ? "صافي القيمة الحالية NPV" : "Total NPV")}</th><th>EUAC (/yr)</th></tr>");
            sb.AppendLine($"<tr><td>{(ar ? "الرصف المرن (أسفلت)" : "Flexible Pavement")}</td><td>${lc.FlexibleInitialCost:N0}</td><td>${lc.FlexibleRehabPV:N0}</td><td>${lc.FlexibleMaintPV:N0}</td><td>-${lc.FlexibleSalvagePV:N0}</td><td><strong>${lc.FlexibleNPV:N0}</strong></td><td>${lc.FlexibleEUAC:N0}</td></tr>");
            sb.AppendLine($"<tr><td>{(ar ? "الرصف الصلب (خرسانة)" : "Rigid Pavement")}</td><td>${lc.RigidInitialCost:N0}</td><td>${lc.RigidRehabPV:N0}</td><td>${lc.RigidMaintPV:N0}</td><td>-${lc.RigidSalvagePV:N0}</td><td><strong>${lc.RigidNPV:N0}</strong></td><td>${lc.RigidEUAC:N0}</td></tr>");
            sb.AppendLine("</table>");
            sb.AppendLine($"<p><strong>{(ar ? "البديل الموصى به اقتصادياً:" : "Economically Recommended Alternative:")}</strong> {E(lc.RecommendedAlternative)} ({(ar ? "وفر صافي" : "NPV Savings")}: <strong>${lc.NpvSavings:N0}</strong>)</p>");
        }

        if (p.GeogridResult is { } gg)
        {
            sb.AppendLine($"<h2>{(ar ? "8. تصميم التسليح بالجيوجريد (NAUE: رصف مرن AASHTO · غير مرصوف Giroud-Han · قدرة التحمل Ev2)" : "8. Geogrid Stabilization Design (NAUE: Paved AASHTO · Unpaved Modified Giroud-Han · Bearing & Ev2)")}</h2>");
            sb.AppendLine($"<p><strong>{(ar ? "المنتج المستخدم:" : "Geogrid Product:")}</strong> {E(gg.ProductUsed)}</p>");
            sb.AppendLine("<table>");
            sb.AppendLine($"<tr><th>{(ar ? "التحليل" : "Module")}</th><th>{(ar ? "بدون تسليح (Unreinforced)" : "Unreinforced")}</th><th>{(ar ? "بتسليح الجيوجريد (Reinforced)" : "Geogrid-Reinforced")}</th><th>{(ar ? "الوفر / التحسن" : "Benefit / Status")}</th></tr>");
            sb.AppendLine($"<tr><td>{(ar ? "أساس الطريق المرصوف (AASHTO 93)" : "Paved Road Base (AASHTO 93)")}</td><td>{gg.PavedUnreinforcedBaseMm:F0} mm</td><td><strong>{gg.PavedReinforcedBaseMm:F0} mm</strong></td><td>BCR = -{gg.PavedBaseReductionPct:F1}% ({gg.PavedAggregateSavedM3PerKm:F0} m³/lane-km)</td></tr>");
            sb.AppendLine($"<tr><td>{(ar ? "طريق غير مرصوف (Modified Giroud-Han 2004)" : "Unpaved Road (Modified Giroud-Han 2004)")}</td><td>{gg.UnpavedUnreinforcedMm:F0} mm</td><td><strong>{gg.UnpavedReinforcedMm:F0} mm</strong></td><td>-{gg.UnpavedSavingsMm:F0} mm ({gg.UnpavedSavingsPct:F1}%)</td></tr>");
            sb.AppendLine($"<tr><td>{(ar ? "قدرة التحمل ومعامل الأمان (FS)" : "Subgrade Bearing Capacity (FS)")}</td><td>FS = {gg.SafetyFactorUnreinf:F2} ({gg.StressAtSubgradeUnreinfKpa:F0} kPa)</td><td><strong>FS = {gg.SafetyFactorReinf:F2}</strong> ({gg.StressAtSubgradeReinfKpa:F0} kPa)</td><td>{(gg.BearingPass ? "<span class='badge-pass'>PASS</span>" : "<span class='badge-fail'>FAIL</span>")}</td></tr>");
            sb.AppendLine($"<tr><td>{(ar ? "معامل اللوح السطحي Ev2" : "Surface Plate Modulus Ev2")}</td><td>{gg.SurfaceEv2UnreinfMpa:F0} MPa</td><td><strong>{gg.SurfaceEv2ReinfMpa:F0} MPa</strong></td><td>{(gg.Ev2Pass ? "<span class='badge-pass'>PASS</span>" : "<span class='badge-fail'>FAIL</span>")}</td></tr>");
            sb.AppendLine("</table>");
        }

        if (p.PaveDesignerResult is { } pd)
        {
            sb.AppendLine($"<h2>{(ar ? "9. تصميم الرصف الخرساني (ACI 330 مواقف · ACPA شوارع · Intermodal ساحات صناعية)" : "9. Concrete Pavement Design (PavementDesigner: ACI 330 · ACPA StreetPave · Intermodal)")}</h2>");
            sb.AppendLine("<table>");
            sb.AppendLine($"<tr><th>{(ar ? "النوع / الفئة" : "Project Type / Category")}</th><th>{(ar ? "سماكة البلاطة D" : "PCC Slab D")}</th><th>{(ar ? "معامل k المكافئ" : "Composite k")}</th><th>{(ar ? "أقصى تباعد فواصل" : "Max Joint Spacing")}</th><th>{(ar ? "قضبان نقل الحمل (Dowels)" : "Dowel Specification")}</th><th>{(ar ? "الإجهاد / الكلال" : "Stress / Fatigue")}</th></tr>");
            sb.AppendLine($"<tr><td>{E(pd.ProjectTypeLabel)}<br/><small>{E(pd.CategoryLabel)}</small></td><td><strong>{pd.RequiredThicknessMm:F0} mm ({pd.RequiredThicknessIn:F1} in)</strong></td><td>{pd.CompositeKPci:N0} pci</td><td>{pd.MaxJointSpacingM:F2} m ({pd.MaxJointSpacingFt:F1} ft)</td><td>{E(pd.DowelRecommendation)}</td><td>{pd.CriticalStressPsi:F0} psi ({pd.FatigueDamagePct:F1}%)</td></tr>");
            sb.AppendLine("</table>");
        }

        if (p.AcpaToolsResult is { } acpa)
        {
            sb.AppendLine($"<h2>{(ar ? "10. أدوات ACPA الحقلية والهندسية (معدل التبخر ACI 305R · معامل k المكافئ · ESAL)" : "10. ACPA Engineering Utilities (ACI 305R Evaporation Rate · Composite k-Value · ESAL)")}</h2>");
            sb.AppendLine("<table>");
            sb.AppendLine($"<tr><th>{(ar ? "معدل التبخر (ACI 305R)" : "Evaporation Rate (ACI 305R)")}</th><th>{(ar ? "تقييم المخاطر" : "Plastic Shrinkage Risk")}</th><th>{(ar ? "معامل k المكافئ" : "Composite k-Value")}</th><th>{(ar ? "ESAL المرن" : "Flexible ESAL")}</th><th>{(ar ? "ESAL الصلب" : "Rigid ESAL")}</th></tr>");
            sb.AppendLine($"<tr><td><strong>{acpa.EvaporationRateKgM2Hr:F2} kg/m²/hr</strong> ({acpa.EvaporationRateLbFt2Hr:F3} lb/ft²/hr)</td><td>{E(acpa.EvaporationRiskLevel)}</td><td><strong>{acpa.CompositeKPci:N0} pci</strong> ({acpa.CompositeKMpaPerM:F1} MPa/m)</td><td>{acpa.FlexibleEsalMillions:F2} M</td><td>{acpa.RigidEsalMillions:F2} M</td></tr>");
            sb.AppendLine("</table>");
            sb.AppendLine($"<p><strong>{(ar ? "توصية الصب في الأجواء الحارة:" : "Hot-Weather Curing Recommendation:")}</strong> {E(acpa.EvaporationRecommendation)}</p>");
        }

        // ===== SIGN-OFF BLOCK =====
        sb.AppendLine("<div class='signoff'>");
        sb.AppendLine($"<h2>{(ar ? "الاعتماد والتوقيعات" : "Approval & Sign-Off")}</h2>");
        sb.AppendLine("<table>");
        sb.AppendLine($"<tr><th>{(ar ? "إعداد المهندس المصمم" : "Prepared By (Design Engineer)")}</th><th>{(ar ? "المراجعة الفنية" : "Checked / Reviewed By")}</th><th>{(ar ? "اعتماد الجهة المالكة / الإشراف" : "Approved By (Authority)")}</th></tr>");
        sb.AppendLine($"<tr><td>{E(p.Designer)}</td><td>{E(p.Reviewer)}</td><td>{E(p.ApprovingAuthority)}</td></tr>");
        sb.AppendLine($"<tr><td>{(ar ? "التوقيع والتاريخ:" : "Signature & Date:")}</td><td>{(ar ? "التوقيع والتاريخ:" : "Signature & Date:")}</td><td>{(ar ? "التوقيع والختم:" : "Signature & Stamp:")}</td></tr>");
        sb.AppendLine("</table></div>");

        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    private static string BuildFlexibleSvg(double acMm, double baseMm, double subbaseMm, string subgradeLabel, bool ar)
    {
        double acH = 38, baseH = 42, subH = subbaseMm > 0 ? 36 : 0, sgH = 34;
        double totalH = acH + baseH + subH + sgH + 20;
        double y = 10;
        var sb = new StringBuilder();
        sb.AppendLine($"<div class='svg-wrap'><svg width='520' height='{totalH:F0}' viewBox='0 0 520 {totalH:F0}' xmlns='http://www.w3.org/2000/svg'>");
        sb.AppendLine($"<rect x='30' y='{y:F0}' width='460' height='{acH:F0}' fill='#374151' stroke='#111827'/>");
        sb.AppendLine($"<text x='260' y='{y + 23:F0}' fill='#ffffff' font-size='12' font-weight='600' text-anchor='middle'>{(ar ? "الأسفلت (HMA)" : "Asphalt Concrete (HMA)")} — {acMm:F0} mm ({acMm / 25.4:F1} in)</text>");
        y += acH;
        sb.AppendLine($"<rect x='30' y='{y:F0}' width='460' height='{baseH:F0}' fill='#d9a066' stroke='#111827'/>");
        sb.AppendLine($"<text x='260' y='{y + 25:F0}' fill='#111827' font-size='12' font-weight='600' text-anchor='middle'>{(ar ? "طبقة الأساس الحصوي" : "Granular Base")} — {baseMm:F0} mm ({baseMm / 25.4:F1} in)</text>");
        y += baseH;
        if (subbaseMm > 0)
        {
            sb.AppendLine($"<rect x='30' y='{y:F0}' width='460' height='{subH:F0}' fill='#f0e0a0' stroke='#111827'/>");
            sb.AppendLine($"<text x='260' y='{y + 22:F0}' fill='#111827' font-size='12' font-weight='600' text-anchor='middle'>{(ar ? "طبقة ما تحت الأساس" : "Granular Subbase")} — {subbaseMm:F0} mm ({subbaseMm / 25.4:F1} in)</text>");
            y += subH;
        }
        sb.AppendLine($"<rect x='30' y='{y:F0}' width='460' height='{sgH:F0}' fill='#a0522d' stroke='#111827'/>");
        sb.AppendLine($"<text x='260' y='{y + 21:F0}' fill='#ffffff' font-size='12' font-weight='600' text-anchor='middle'>{(ar ? "التربة التأسيسية" : "Prepared Subgrade")} ({E(subgradeLabel)})</text>");
        sb.AppendLine("</svg></div>");
        return sb.ToString();
    }

    private static string BuildRigidSvg(double slabMm, string subgradeLabel, bool ar)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<div class='svg-wrap'><svg width='520' height='140' viewBox='0 0 520 140' xmlns='http://www.w3.org/2000/svg'>");
        sb.AppendLine("<rect x='30' y='10' width='460' height='50' fill='#b0bec5' stroke='#111827'/>");
        sb.AppendLine($"<text x='260' y='40' fill='#111827' font-size='12' font-weight='600' text-anchor='middle'>{(ar ? "البلاطة الخرسانية (PCC Slab)" : "PCC Concrete Slab")} — {slabMm:F0} mm ({slabMm / 25.4:F1} in)</text>");
        sb.AppendLine("<rect x='30' y='60' width='460' height='34' fill='#f0e0a0' stroke='#111827'/>");
        sb.AppendLine($"<text x='260' y='81' fill='#111827' font-size='12' font-weight='600' text-anchor='middle'>{(ar ? "طبقة ما تحت الأساس (150 مم)" : "Granular Subbase (150 mm nominal)")}</text>");
        sb.AppendLine("<rect x='30' y='94' width='460' height='36' fill='#a0522d' stroke='#111827'/>");
        sb.AppendLine($"<text x='260' y='116' fill='#ffffff' font-size='12' font-weight='600' text-anchor='middle'>{(ar ? "التربة التأسيسية" : "Subgrade")} ({E(subgradeLabel)})</text>");
        sb.AppendLine("</svg></div>");
        return sb.ToString();
    }

    // ===== Pure-C# PDF 1.4 Fallback =====
    private sealed record PdfLine(string Text, bool IsHeader = false, bool IsTitle = false);

    private static List<PdfLine> BuildFallbackPdfLines(PavementProject p)
    {
        p.Traffic.ComputeESAL();
        var lines = new List<PdfLine>
        {
            new($"PAVEMENT DESIGN REPORT - {p.ProjectName}", IsTitle: true),
            new($"Authority: {p.ApprovingAuthority} | Location: {p.Location} | Doc: {p.DocumentNo}"),
            new($"Design W18: {p.Traffic.DesignESAL:F3} M ESAL | Date: {p.DateCreated:yyyy-MM-dd}"),
            new("")
        };
        if (p.Shc308Result is { } s)
        {
            lines.Add(new("SHC 308 DESIGN (EMPIRICAL + MECHANISTIC)", IsHeader: true));
            lines.Add(new($"AC: {s.TotalAcMm:F0} mm | Base: {s.GranularBaseMm:F0} mm | Subbase: {s.SubbaseMm:F0} mm | Binder: {s.RecommendedBinderPG}"));
            lines.Add(new($"SN req: {s.RequiredSN:F2} | SN prov: {s.ProvidedSN:F2} | et: {s.TensileStrainMicro:F1} ue | ec: {s.CompressiveStrainMicro:F1} ue"));
        }
        if (p.FlexibleResult is { } f)
        {
            lines.Add(new("AASHTO 1993 FLEXIBLE", IsHeader: true));
            lines.Add(new($"SN req: {f.RequiredSN:F2} | SN prov: {f.SNProvided:F2} | AC {f.ACThickness:F1} in / Base {f.BaseThickness:F1} in / Subbase {f.SubbaseThickness:F1} in"));
        }
        if (p.RigidResult is { } r)
        {
            lines.Add(new("AASHTO 1993 RIGID", IsHeader: true));
            lines.Add(new($"Slab D: {r.SlabThickness:F1} in ({r.SlabThickness * 25.4:F0} mm) | Effective k: {r.KEffective:N0} pci"));
        }
        return lines;
    }

    private static string EscapePdfString(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char ch in text) sb.Append(ch >= 32 && ch <= 126 ? ch : ' ');
        return sb.ToString().Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    }

    private static byte[] GenerateSimplePdf(string title, List<PdfLine> lines)
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true);
        void W(string s) => bw.Write(Encoding.ASCII.GetBytes(s));
        var offsets = new List<long> { 0 };
        W("%PDF-1.4\n");
        offsets.Add(ms.Position); W("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        offsets.Add(ms.Position); W("2 0 obj\n<< /Type /Pages /Kids [ 5 0 R ] /Count 1 >>\nendobj\n");
        offsets.Add(ms.Position); W("3 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n");
        offsets.Add(ms.Position); W("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>\nendobj\n");
        var content = new StringBuilder();
        double y = 744;
        foreach (var line in lines)
        {
            if (y < 60) break;
            string font = (line.IsTitle || line.IsHeader) ? "/F2" : "/F1";
            int size = line.IsTitle ? 14 : line.IsHeader ? 11 : 9;
            content.Append(CultureInfo.InvariantCulture, $"BT {font} {size} Tf 48 {y:F1} Td ({EscapePdfString(line.Text)}) Tj ET\n");
            y -= line.IsTitle ? 22 : line.IsHeader ? 18 : 14;
        }
        byte[] stream = Encoding.ASCII.GetBytes(content.ToString());
        offsets.Add(ms.Position); W("5 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents 6 0 R >>\nendobj\n");
        offsets.Add(ms.Position); W($"6 0 obj\n<< /Length {stream.Length} >>\nstream\n"); bw.Write(stream); W("\nendstream\nendobj\n");
        long xref = ms.Position;
        W($"xref\n0 {offsets.Count}\n0000000000 65535 f \n");
        for (int i = 1; i < offsets.Count; i++) W($"{offsets[i]:D10} 00000 n \n");
        W($"trailer\n<< /Size {offsets.Count} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        bw.Flush();
        return ms.ToArray();
    }
}
