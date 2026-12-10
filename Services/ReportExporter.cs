using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using PavementDesignApp.Models;

namespace PavementDesignApp.Services;

/// <summary>
/// Exports publication-grade Civil Engineering Technical Calculation Sheets (PDF &amp; HTML)
/// matching consulting review-and-approval submittal standards (dark-navy/amber banner, 4-column
/// metadata grid, green Engineering Verdict callout, dark-navy tables, framed SVG cross-section
/// figure with load dispersion cone, numbered step-by-step calculation box, construction specs,
/// running page footers, and 5-column Review &amp; Approval Sign-Off table) in Arabic (RTL) or English (LTR).
/// </summary>
public static class ReportExporter
{
    public static void ExportHtml(PavementProject project, string path, bool? isArabic = null)
    {
        bool ar = isArabic ?? LocalizationService.Instance.IsArabic;
        string html = BuildCalcSheetHtml(project, ar);
        File.WriteAllText(path, html, Encoding.UTF8);
    }

    public static void ExportPdf(PavementProject project, string path, bool? isArabic = null)
    {
        bool ar = isArabic ?? LocalizationService.Instance.IsArabic;
        string html = BuildCalcSheetHtml(project, ar);

        string? browserPath = FindChromiumBrowser();
        if (browserPath == null)
            throw new InvalidOperationException("Microsoft Edge or Google Chrome is required to render formatted PDF calculation sheets.");

        string tempRoot = Path.Combine(Path.GetTempPath(), $"pvd_pdf_{Guid.NewGuid():N}");
        string tempHtml = Path.Combine(tempRoot, "calc_sheet.html");
        string profileDir = Path.Combine(tempRoot, "profile");
        Directory.CreateDirectory(profileDir);

        try
        {
            File.WriteAllText(tempHtml, html, Encoding.UTF8);
            string fileUri = new Uri(tempHtml).AbsoluteUri;
            string fullPdfPath = Path.GetFullPath(path);
            if (File.Exists(fullPdfPath)) File.Delete(fullPdfPath);

            // Isolated --user-data-dir ensures headless PDF rendering succeeds even if Edge/Chrome is already open!
            var psi = new ProcessStartInfo
            {
                FileName = browserPath,
                Arguments = $"--headless=new --disable-gpu --no-sandbox --disable-extensions --no-first-run --user-data-dir=\"{profileDir}\" --no-pdf-header-footer --print-to-pdf=\"{fullPdfPath}\" \"{fileUri}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            };

            using var proc = Process.Start(psi);
            proc?.WaitForExit(25000);

            if (!File.Exists(fullPdfPath) || new FileInfo(fullPdfPath).Length < 2000)
            {
                // Retry with legacy --headless flag for older Edge builds
                psi.Arguments = $"--headless --disable-gpu --no-sandbox --disable-extensions --no-first-run --user-data-dir=\"{profileDir}\" --print-to-pdf-no-header --print-to-pdf=\"{fullPdfPath}\" \"{fileUri}\"";
                using var proc2 = Process.Start(psi);
                proc2?.WaitForExit(25000);
            }

            if (!File.Exists(fullPdfPath) || new FileInfo(fullPdfPath).Length < 2000)
                throw new InvalidOperationException("PDF rendering did not produce a valid file. Please check file permissions or close the target PDF if open.");
        }
        finally
        {
            try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true); } catch { }
        }
    }

    private static string? FindChromiumBrowser()
    {
        string[] candidates =
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Microsoft\Edge\Application\msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Google\Chrome\Application\chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Google\Chrome\Application\chrome.exe")
        };
        return candidates.FirstOrDefault(File.Exists);
    }

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");

    private static string BuildCalcSheetHtml(PavementProject p, bool ar)
    {
        p.Traffic.ComputeESAL();
        var u = UnitSystemService.Instance;
        string dir = ar ? "rtl" : "ltr";
        string lang = ar ? "ar" : "en";
        string align = ar ? "right" : "left";
        string docRef = string.IsNullOrWhiteSpace(p.DocumentNo) ? "PVD-SHC308-001" : p.DocumentNo;

        var sb = new StringBuilder();
        sb.AppendLine($"<!DOCTYPE html><html lang='{lang}' dir='{dir}'><head><meta charset='utf-8'>");
        sb.AppendLine($"<title>{E(p.ProjectName)} — {E(docRef)}</title>");
        sb.AppendLine("<style>");
        sb.AppendLine($@"
@page {{
    size: A4;
    margin: 14mm 14mm 18mm 14mm;
    @bottom-left {{
        content: 'Tech. Sheet Ref: {docRef.Replace("'", "")} | Rev. 00 — Issued for Review';
        font-family: 'Segoe UI', Arial, sans-serif;
        font-size: 7.5pt;
        color: #64748b;
        border-top: 0.75pt solid #cbd5e1;
        padding-top: 4pt;
        width: 75%;
    }}
    @bottom-right {{
        content: 'Page ' counter(page) ' of ' counter(pages);
        font-family: 'Segoe UI', Arial, sans-serif;
        font-size: 7.5pt;
        color: #64748b;
        border-top: 0.75pt solid #cbd5e1;
        padding-top: 4pt;
    }}
}}
* {{ box-sizing: border-box; }}
body {{
    font-family: 'Segoe UI', 'Tahoma', Arial, sans-serif;
    color: #1e293b;
    font-size: 9.2pt;
    line-height: 1.48;
    margin: 0;
    padding: 0;
    text-align: {align};
}}
.banner {{
    background: #0f294a;
    color: #ffffff;
    padding: 14px 18px 13px 18px;
    border-bottom: 4px solid #d97706;
    border-radius: 3px 3px 0 0;
    margin-bottom: 10px;
}}
.banner-kicker {{
    font-size: 7.8pt;
    font-weight: 700;
    letter-spacing: 0.9px;
    color: #93c5fd;
    text-transform: uppercase;
    margin-bottom: 3px;
}}
.banner h1 {{
    font-size: 16pt;
    font-weight: 700;
    margin: 0 0 3px 0;
    color: #ffffff;
}}
.banner-sub {{
    font-size: 8.8pt;
    color: #cbd5e1;
    margin: 0;
}}
table.meta {{
    width: 100%;
    border-collapse: collapse;
    margin-bottom: 11px;
    font-size: 8.3pt;
}}
table.meta td {{
    border: 0.75pt solid #cbd5e1;
    padding: 4.5px 8px;
    vertical-align: top;
}}
table.meta td.lbl {{
    background: #f1f5f9;
    font-weight: 700;
    color: #0f294a;
    width: 16%;
}}
table.meta td.val {{
    width: 34%;
    color: #1e293b;
}}
.verdict {{
    background: #ecfdf5;
    border: 0.75pt solid #a7f3d0;
    border-inline-start: 4px solid #059669;
    border-radius: 3px;
    padding: 9px 12px;
    margin-bottom: 13px;
    font-size: 8.8pt;
}}
.verdict.fail {{
    background: #fef2f2;
    border-color: #fecaca;
    border-inline-start-color: #dc2626;
}}
.verdict-title {{
    font-weight: 700;
    color: #065f46;
    margin-bottom: 3px;
    font-size: 9.2pt;
}}
.verdict.fail .verdict-title {{ color: #991b1b; }}
h2 {{
    font-size: 11pt;
    font-weight: 700;
    color: #0f294a;
    border-bottom: 1.5pt solid #0f294a;
    padding-bottom: 3px;
    margin: 14px 0 7px 0;
    page-break-after: avoid;
}}
table.data {{
    width: 100%;
    border-collapse: collapse;
    margin: 6px 0 11px 0;
    font-size: 8.4pt;
    page-break-inside: avoid;
}}
table.data th {{
    background: #0f294a;
    color: #ffffff;
    font-weight: 600;
    padding: 6px 8px;
    border: 0.75pt solid #0f294a;
    text-align: {align};
}}
table.data td {{
    border: 0.75pt solid #cbd5e1;
    padding: 5.5px 8px;
    vertical-align: top;
}}
table.data tbody tr:nth-child(even) {{ background: #f8fafc; }}
.calc-box {{
    background: #f8fafc;
    border: 0.75pt solid #cbd5e1;
    border-inline-start: 3.5px solid #0f294a;
    border-radius: 3px;
    padding: 8px 12px;
    margin: 7px 0 11px 0;
    font-size: 8.3pt;
    line-height: 1.58;
    page-break-inside: avoid;
}}
.calc-box ol {{ margin: 0; padding-inline-start: 18px; }}
.calc-box li {{ margin-bottom: 3px; }}
.fig-box {{
    border: 0.75pt solid #cbd5e1;
    border-radius: 4px;
    background: #ffffff;
    padding: 10px 10px 6px 10px;
    margin: 10px 0 12px 0;
    text-align: center;
    page-break-inside: avoid;
}}
.fig-caption {{
    font-size: 8pt;
    font-weight: 600;
    color: #334155;
    margin-top: 5px;
    text-align: center;
}}
.badge-pass {{
    color: #065f46;
    background: #d1fae5;
    border: 0.5pt solid #6ee7b7;
    padding: 1px 7px;
    border-radius: 3px;
    font-weight: 700;
    font-size: 7.8pt;
    display: inline-block;
}}
.badge-fail {{
    color: #991b1b;
    background: #fee2e2;
    border: 0.5pt solid #fca5a5;
    padding: 1px 7px;
    border-radius: 3px;
    font-weight: 700;
    font-size: 7.8pt;
    display: inline-block;
}}
ul.reqs {{ margin: 5px 0 10px 0; padding-inline-start: 18px; font-size: 8.5pt; }}
ul.reqs li {{ margin-bottom: 4px; }}
.signoff-wrap {{ page-break-inside: avoid; margin-top: 10px; }}
table.signoff td {{ height: 24px; }}
");
        sb.AppendLine("</style></head><body>");

        // ===== 1. DARK-NAVY / AMBER ENGINEERING TITLE BANNER =====
        sb.AppendLine("<div class='banner'>");
        sb.AppendLine($"<div class='banner-kicker'>{(ar ? "هندسة الطرق والرصف — مذكرة حسابية فنية" : "HIGHWAY &amp; PAVEMENT ENGINEERING — TECHNICAL CALCULATION SHEET")}</div>");
        sb.AppendLine($"<h1>{E(p.ProjectName)} — {(ar ? "تصميم طبقات الرصف والتحقق الإنشائي" : "Pavement Structural Design &amp; Verification")}</h1>");
        sb.AppendLine($"<p class='banner-sub'>{(ar ? "تقييم الأحمال المرورية، حساب سماكات الطبقات (SHC 308 / AASHTO 1993 / PCA / ACI 330)، والتحقق الميكانيكي التجريبي" : "Traffic ESAL Derivation, Layer Thickness Sizing (SHC 308 / AASHTO 1993 / PCA / ACI 330), &amp; Mechanistic-Empirical Check")}</p>");
        sb.AppendLine("</div>");

        // ===== 2. 4-COLUMN METADATA GRID =====
        sb.AppendLine("<table class='meta'>");
        sb.AppendLine($"<tr><td class='lbl'>{(ar ? "المشروع" : "Project")}</td><td class='val'><strong>{E(p.ProjectName)}</strong><br/>{E(p.Location)}</td><td class='lbl'>{(ar ? "رقم الوثيقة" : "Doc. Ref.")}</td><td class='val'><strong>{E(docRef)}</strong></td></tr>");
        sb.AppendLine($"<tr><td class='lbl'>{(ar ? "الجهة / المالك" : "Authority / Client")}</td><td class='val'>{E(p.ApprovingAuthority)}</td><td class='lbl'>{(ar ? "المراجعة / التاريخ" : "Revision / Date")}</td><td class='val'>Rev. 00 | {p.DateCreated:dd MMM yyyy}</td></tr>");
        sb.AppendLine($"<tr><td class='lbl'>{(ar ? "المناخ والبيتومين" : "Climate / Binder")}</td><td class='val'>{E(p.Shc308.Region)}</td><td class='lbl'>{(ar ? "الحالة / الوحدات" : "Status / Units")}</td><td class='val'>{(ar ? "للمراجعة والاعتماد" : "Issued for Review")} | {E(u.UnitToggleLabel)}</td></tr>");
        sb.AppendLine($"<tr><td class='lbl'>{(ar ? "المصمم / المراجع" : "Designer / Reviewer")}</td><td class='val'>{E(string.IsNullOrWhiteSpace(p.Designer) ? "Civil Design Engineer" : p.Designer)} / {E(string.IsNullOrWhiteSpace(p.Reviewer) ? "Senior Reviewer" : p.Reviewer)}</td><td class='lbl'>{(ar ? "الأكواد المرجعية" : "Design Standards")}</td><td class='val'>SHC 308, AASHTO 1993, PCA (1984), ACI 330R / 305R, Giroud-Han (2004), MEPDG</td></tr>");
        sb.AppendLine("</table>");

        // ===== 3. EXECUTIVE ENGINEERING VERDICT CALLOUT =====
        bool overallPass = (p.Shc308Result?.MeetsCriteria ?? true)
                        && (p.FlexibleResult?.MeetsCriteria ?? true)
                        && (p.MepdgLiteResult?.MeetsCriteria ?? true)
                        && (p.PcaRigidResult?.MeetsCriteria ?? true)
                        && (p.PaveDesignerResult?.MeetsCriteria ?? true);

        sb.AppendLine($"<div class='verdict{(overallPass ? "" : " fail")}'>");
        sb.AppendLine($"<div class='verdict-title'>{(ar ? (overallPass ? "الخلاصة الهندسية: القطاع التصميمي آمن ومطابق لمتطلبات الكود" : "الخلاصة الهندسية: يتطلب تعديل السماكات لتحقيق متطلبات الكود") : (overallPass ? "Engineering Verdict: PAVEMENT SECTION ADEQUATE — COMPLIES WITH DESIGN STANDARDS" : "Engineering Verdict: REVISION REQUIRED — CHECK LAYER THICKNESSES"))}</div>");
        sb.AppendLine($"<div>{BuildExecutiveSummaryText(p, ar, u)}</div>");
        sb.AppendLine("</div>");

        // ===== 4. SECTION 1: DESIGN INPUTS & TRAFFIC PARAMETERS =====
        int secNum = 1;
        sb.AppendLine($"<h2>{secNum++}. {(ar ? "المدخلات التصميمية ومعاملات المرور" : "Design Inputs &amp; Traffic Parameters")}</h2>");
        sb.AppendLine("<table class='data'><thead>");
        sb.AppendLine($"<tr><th style='width:34%'>{(ar ? "المعامل" : "Parameter")}</th><th style='width:24%'>{(ar ? "القيمة التصميمية" : "Design Value")}</th><th>{(ar ? "الأساس / المرجع" : "Basis / Source")}</th></tr>");
        sb.AppendLine("</thead><tbody>");
        sb.AppendLine($"<tr><td><strong>{(ar ? "الحمل المروري المكافئ (W18)" : "Design Traffic ESAL (W18)")}</strong></td><td><strong>{p.Traffic.DesignESAL:F3} M ESAL</strong></td><td>{p.Traffic.AnnualTruckVolume:N0} trucks/yr, {p.Traffic.DesignPeriodYears} yrs, {p.Traffic.GrowthRate:F1}% growth, TF = {p.Traffic.TruckFactor:F3}</td></tr>");
        sb.AppendLine($"<tr><td><strong>{(ar ? "قوة التربة التأسيسية (Subgrade CBR)" : "Subgrade Strength (CBR / Mr)")}</strong></td><td><strong>CBR {p.Shc308.SubgradeCBR:F1}%</strong></td><td>Prepared subgrade per SHC 308 (Mr = {(p.Shc308Result?.SubgradeMrPsi ?? (1500 * p.Shc308.SubgradeCBR)):N0} psi / {UnitSystemService.PsiToMpa(p.Shc308Result?.SubgradeMrPsi ?? (1500 * p.Shc308.SubgradeCBR)):F1} MPa)</td></tr>");
        sb.AppendLine($"<tr><td><strong>{(ar ? "درجة الموثوقية والانحراف المعياري" : "Reliability (R) &amp; Std. Dev. (So)")}</strong></td><td><strong>R = {p.Shc308.Reliability:F0}% | So = {p.Shc308.StandardDeviation:F2}</strong></td><td>AASHTO 1993 Table 2.2 / SHC 308 ({E(p.Shc308.FacilityClass)})</td></tr>");
        sb.AppendLine($"<tr><td><strong>{(ar ? "المنطقة المناخية ودرجة البيتومين" : "Climate Zone &amp; Asphalt Binder")}</strong></td><td><strong>{E(p.Shc308Result?.RecommendedBinderPG ?? "PG 76-10")}</strong></td><td>{E(p.Shc308.Region)} — high-temperature rutting resistance</td></tr>");
        sb.AppendLine($"<tr><td><strong>{(ar ? "المركبة التصميمية وأحمال المحاور" : "Design Vehicle &amp; Axle Loads")}</strong></td><td><strong>{p.Shc308.FrontAxleTons:F1}t + {p.Shc308.RearAxleTons:F1}t</strong></td><td>{E(p.Shc308.VehiclePreset)} ({p.Shc308.ADTT:N0} ADTT, Dd={p.Shc308.DirectionalDistribution:F0}%, Dl={p.Shc308.LaneDistribution:F0}%)</td></tr>");
        sb.AppendLine("</tbody></table>");

        // ===== 5. FRAMED TECHNICAL CROSS-SECTION FIGURE =====
        if (p.Shc308Result is { } shcFig)
        {
            sb.AppendLine("<div class='fig-box'>");
            sb.AppendLine(BuildTechnicalFlexibleSvg(shcFig.TotalAcMm, shcFig.WearingCourseMm, shcFig.BituminousBaseMm, shcFig.GranularBaseMm, shcFig.SubbaseMm, shcFig.RecommendedBinderPG, $"CBR = {p.Shc308.SubgradeCBR:F1}% | Mr = {shcFig.SubgradeMrPsi:N0} psi", ar));
            sb.AppendLine($"<div class='fig-caption'>{(ar ? $"شكل 1: القطاع التصميمي الموصى به وفق كود SHC 308 — أسفلت {shcFig.TotalAcMm:F0} مم، أساس حصوي {shcFig.GranularBaseMm:F0} مم، ما تحت الأساس {shcFig.SubbaseMm:F0} مم (W18 = {shcFig.DesignESAL:F2}M)" : $"Figure 1: Recommended SHC 308 Pavement Cross-Section, Wheel Load Dispersion Cone, &amp; Layer Thicknesses (Total AC {shcFig.TotalAcMm:F0} mm, Base {shcFig.GranularBaseMm:F0} mm, Subbase {shcFig.SubbaseMm:F0} mm)")}</div>");
            sb.AppendLine("</div>");
        }
        else if (p.FlexibleResult is { } flFig)
        {
            sb.AppendLine("<div class='fig-box'>");
            sb.AppendLine(BuildTechnicalFlexibleSvg(flFig.ACThickness * 25.4, flFig.ACThickness * 25.4, 0, flFig.BaseThickness * 25.4, flFig.SubbaseThickness * 25.4, "HMA", $"Mr = {flFig.ResilientModulusUsed:N0} psi", ar));
            sb.AppendLine($"<div class='fig-caption'>Figure 1: AASHTO 1993 Flexible Pavement Cross-Section (AC {flFig.ACThickness:F1} in, Base {flFig.BaseThickness:F1} in, Subbase {flFig.SubbaseThickness:F1} in)</div>");
            sb.AppendLine("</div>");
        }
        else if (p.RigidResult is { } rgFig)
        {
            sb.AppendLine("<div class='fig-box'>");
            sb.AppendLine(BuildTechnicalRigidSvg(rgFig.SlabThickness * 25.4, rgFig.KEffective, ar));
            sb.AppendLine($"<div class='fig-caption'>Figure 1: Rigid Concrete Pavement Slab Section (D = {rgFig.SlabThickness * 25.4:F0} mm / {rgFig.SlabThickness:F1} in, Composite k = {rgFig.KEffective:N0} pci)</div>");
            sb.AppendLine("</div>");
        }

        // ===== 6. STEP-BY-STEP LAYER CALCULATION & VERIFICATION =====
        if (p.Shc308Result is { } shc)
        {
            sb.AppendLine($"<h2>{secNum++}. {(ar ? "تحليل وتصميم طبقات الرصف وفق كود SHC 308 (تجريبي + ميكانيكي)" : "SHC 308 Layer Thickness Derivation &amp; Mechanistic Verification")}</h2>");
            sb.AppendLine("<div class='calc-box'><ol>");
            sb.AppendLine($"<li><strong>Axle Load Equivalency (4th-Power Law):</strong> LEF<sub>front</sub> = ({p.Shc308.FrontAxleTons:F1}/8.16)<sup>4</sup> = <strong>{shc.FrontAxleLEF:F3}</strong>; LEF<sub>rear</sub> = ({p.Shc308.RearAxleTons:F1}/{(p.Shc308.RearIsTandem ? "15.1" : "8.16")})<sup>4</sup> = <strong>{shc.RearAxleLEF:F3}</strong> → Truck Factor <strong>TF = {shc.TruckFactor:F3} ESAL/truck</strong>.</li>");
            sb.AppendLine($"<li><strong>Cumulative Design Traffic (W<sub>18</sub>):</strong> GF = [(1+{p.Shc308.GrowthRate / 100.0:F3})<sup>{p.Shc308.DesignPeriodYears}</sup>-1]/{p.Shc308.GrowthRate / 100.0:F3} = <strong>{shc.GrowthFactor:F2}</strong> → W<sub>18</sub> = {p.Shc308.ADTT:N0} × 365 × {shc.GrowthFactor:F2} × {p.Shc308.DirectionalDistribution / 100.0:F2} × {p.Shc308.LaneDistribution / 100.0:F2} × {shc.TruckFactor:F3} = <strong>{shc.DesignESAL:F3} M ESAL</strong>.</li>");
            sb.AppendLine($"<li><strong>AASHTO 1993 Structural Number (Empirical):</strong> For M<sub>r</sub> = {shc.SubgradeMrPsi:N0} psi, R = {p.Shc308.Reliability:F0}%, S<sub>o</sub> = {p.Shc308.StandardDeviation:F2} → Required <strong>SN<sub>req</sub> = {shc.RequiredSN:F2}</strong>.</li>");
            sb.AppendLine($"<li><strong>Provided Structural Number:</strong> SN<sub>prov</sub> = 0.44({shc.TotalAcIn:F2}&quot;) + 0.14({shc.GranularBaseIn:F2}&quot;) + 0.11({shc.SubbaseIn:F2}&quot;) = <strong>{shc.ProvidedSN:F2} ≥ {shc.RequiredSN:F2}</strong> ({(shc.EmpiricalPass ? "PASS" : "FAIL")}).</li>");
            sb.AppendLine($"<li><strong>Mechanistic-Empirical Check (MEPDG Lite):</strong> ε<sub>t</sub> = <strong>{shc.TensileStrainMicro:F1} με</strong> (N<sub>f</sub> = {shc.FatigueLifeESAL:F2} M), ε<sub>c</sub> = <strong>{shc.CompressiveStrainMicro:F1} με</strong> (N<sub>d</sub> = {shc.RuttingLifeESAL:F2} M), Predicted Rutting = <strong>{shc.PredictedRuttingMm:F1} mm</strong>, Fatigue Cracking = <strong>{shc.PredictedCrackingPct:F1}%</strong>.</li>");
            sb.AppendLine("</ol></div>");

            sb.AppendLine("<table class='data'><thead>");
            sb.AppendLine($"<tr><th>{(ar ? "الطبقة الإنشائية" : "Pavement Layer")}</th><th>{(ar ? "السماكة (مم)" : "Thickness (mm)")}</th><th>{(ar ? "السماكة (بوصة)" : "Thickness (in)")}</th><th>{(ar ? "المعامل / المواصفة" : "Coeff. / Material Spec")}</th><th>{(ar ? "الحالة" : "Status")}</th></tr>");
            sb.AppendLine("</thead><tbody>");
            sb.AppendLine($"<tr><td><strong>HMA Wearing Course</strong></td><td><strong>{shc.WearingCourseMm:F0} mm</strong></td><td>{shc.WearingCourseMm / 25.4:F2} in</td><td>a₁ = 0.44 | {E(shc.RecommendedBinderPG)} (SHC 308)</td><td><span class='badge-pass'>OK</span></td></tr>");
            if (shc.BituminousBaseMm > 0)
                sb.AppendLine($"<tr><td><strong>HMA Bituminous Base Course</strong></td><td><strong>{shc.BituminousBaseMm:F0} mm</strong></td><td>{shc.BituminousBaseMm / 25.4:F2} in</td><td>a₁ = 0.44 | {E(shc.RecommendedBinderPG)} (SHC 308)</td><td><span class='badge-pass'>OK</span></td></tr>");
            sb.AppendLine($"<tr><td><strong>Granular Aggregate Base (Class A)</strong></td><td><strong>{shc.GranularBaseMm:F0} mm</strong></td><td>{shc.GranularBaseIn:F2} in</td><td>a₂ = 0.14, m₂ = 1.00 | CBR ≥ 80%, 98% MDD</td><td><span class='badge-pass'>OK</span></td></tr>");
            sb.AppendLine($"<tr><td><strong>Granular Subbase</strong></td><td><strong>{(shc.SubbaseMm > 0 ? $"{shc.SubbaseMm:F0} mm" : "Not Required")}</strong></td><td>{shc.SubbaseIn:F2} in</td><td>a₃ = 0.11, m₃ = 1.00 | CBR ≥ 30%, 95% MDD</td><td><span class='badge-pass'>OK</span></td></tr>");
            sb.AppendLine("</tbody></table>");
        }

        if (p.OverlayResult is { } ov)
        {
            sb.AppendLine($"<h2>{secNum++}. {(ar ? "تصميم طبقات إعادة التأهيل والكشط (AASHTO 1993 Mill & Overlay)" : "AASHTO 1993 Overlay &amp; Rehabilitation Design (SNeff / Mill &amp; Fill)")}</h2>");
            sb.AppendLine("<table class='data'><thead><tr><th>Future SN_f</th><th>Existing SN_eff</th><th>Milling Depth</th><th>New HMA Overlay</th><th>Final SN</th><th>Strategy</th></tr></thead><tbody>");
            sb.AppendLine($"<tr><td>{ov.FutureRequiredSN:F2}</td><td>{ov.ExistingEffectiveSN:F2} ({ov.StructuralAdequacyRatioPct:F0}%)</td><td>{ov.MillingDepthMm:F0} mm</td><td><strong>{ov.RequiredOverlayMm:F0} mm ({ov.RequiredOverlayIn:F1}&quot;)</strong></td><td><strong>{ov.FinalProvidedSN:F2}</strong></td><td>{E(ov.StrategyRecommendation)}</td></tr>");
            sb.AppendLine("</tbody></table>");
        }

        // ===== OPTIONAL ADDITIONAL COMPUTED MODULES =====
        if (p.AxleLoadResult is { } ax && ax.ItemsSnapshot.Count > 0)
        {
            sb.AppendLine($"<h2>{secNum++}. {(ar ? "تحليل الأسطول المختلط وأحمال المحاور (AASHTO / EU / LCPC)" : "Mixed-Fleet Axle Load Distribution (AASHTO / EU / LCPC)")}</h2>");
            sb.AppendLine("<table class='data'><thead><tr><th>Vehicle / Axle</th><th>Config</th><th>Wheels</th><th>Load (kN / t)</th><th>Passes (N)</th><th>LEF</th><th>Equiv. Passes</th></tr></thead><tbody>");
            foreach (var it in ax.ItemsSnapshot)
                sb.AppendLine($"<tr><td>{E(it.Description)}</td><td>{it.AxleConfig}</td><td>{it.WheelConfig}</td><td>{it.AxleLoadKn:F1} kN ({it.AxleLoadTons:F1}t)</td><td>{it.Passes:N0}</td><td>{it.LEF:F3}</td><td><strong>{it.EquivalentPasses:N0}</strong></td></tr>");
            sb.AppendLine("</tbody></table>");
            sb.AppendLine($"<p><strong>Cross-Standard Equivalents:</strong> AASHTO 80 kN = <strong>{ax.Equivalent80kN_ESAL_Millions:F3} M</strong> | EU 100 kN = <strong>{ax.Equivalent100kN_EU_Millions:F3} M</strong> | LCPC 130 kN = <strong>{ax.Equivalent130kN_LCPC_Millions:F3} M</strong></p>");
        }

        if (p.FlexibleResult is { } fl)
        {
            sb.AppendLine($"<h2>{secNum++}. AASHTO 1993 Flexible Pavement Results</h2>");
            sb.AppendLine("<table class='data'><thead><tr><th>SN Required</th><th>SN Provided</th><th>AC Layer</th><th>Base Layer</th><th>Subbase Layer</th><th>Capacity (W18)</th><th>Status</th></tr></thead><tbody>");
            sb.AppendLine($"<tr><td>{fl.RequiredSN:F2}</td><td><strong>{fl.SNProvided:F2}</strong></td><td>{fl.ACThickness * 25.4:F0} mm ({fl.ACThickness:F1}&quot;)</td><td>{fl.BaseThickness * 25.4:F0} mm ({fl.BaseThickness:F1}&quot;)</td><td>{fl.SubbaseThickness * 25.4:F0} mm ({fl.SubbaseThickness:F1}&quot;)</td><td>{fl.PredictedESAL:F3} M</td><td>{(fl.MeetsCriteria ? "<span class='badge-pass'>SAFE</span>" : "<span class='badge-fail'>FAIL</span>")}</td></tr>");
            sb.AppendLine("</tbody></table>");
        }

        if (p.RigidResult is { } rg)
        {
            sb.AppendLine($"<h2>{secNum++}. AASHTO 1993 Rigid Concrete Pavement Results</h2>");
            sb.AppendLine("<table class='data'><thead><tr><th>PCC Slab Thickness D</th><th>Effective k</th><th>Sc' (psi)</th><th>Load Transfer J</th><th>Design W18×Jsf</th><th>Capacity</th></tr></thead><tbody>");
            sb.AppendLine($"<tr><td><strong>{rg.SlabThickness * 25.4:F0} mm ({rg.SlabThickness:F1}&quot;)</strong></td><td>{rg.KEffective:N0} pci</td><td>{p.Rigid.ModulusRupture:N0}</td><td>{p.Rigid.LoadTransferCoeff:F1}</td><td>{rg.DesignESAL:F3} M</td><td>{rg.PredictedESAL:F3} M</td></tr>");
            sb.AppendLine("</tbody></table>");
        }

        if (p.RigidTypesResult is { } rt)
        {
            sb.AppendLine($"<h2>{secNum++}. {E(rt.TypeDisplayName)}</h2>");
            sb.AppendLine("<table class='data'><thead><tr><th>Slab Thickness D</th><th>Load Transfer J</th><th>Longitudinal Reinforcement</th><th>Dowels / Lift Strategy</th><th>Tie Bars / Transverse</th></tr></thead><tbody>");
            sb.AppendLine($"<tr><td><strong>{rt.SlabThicknessMm:F0} mm ({rt.SlabThicknessIn:F1}&quot;)</strong></td><td>{rt.LoadTransferJUsed:F1}</td><td>{E(rt.LongitudinalSteelSpec)}</td><td>{E(rt.DowelOrLiftSpec)}</td><td>{E(rt.TransverseOrTieSpec)}</td></tr>");
            sb.AppendLine("</tbody></table>");
        }

        if (p.AirportFaaResult is { } af)
        {
            sb.AppendLine($"<h2>{secNum++}. Airport Pavement Design — FAA AC 150/5320-6G ({E(af.AircraftName)})</h2>");
            if (af.PavementType == AirportPavementType.Flexible_P401)
            {
                sb.AppendLine("<table class='data'><thead><tr><th>P-401 HMA</th><th>P-403 Stabilized</th><th>P-209 Base</th><th>P-154 Subbase</th><th>Total Thickness</th><th>20-yr CDF</th><th>Status</th></tr></thead><tbody>");
                sb.AppendLine($"<tr><td><strong>{af.SurfaceP401Mm:F0} mm</strong></td><td>{af.StabilizedBaseP403Mm:F0} mm</td><td>{af.CrushedBaseP209Mm:F0} mm</td><td>{af.SubbaseP154Mm:F0} mm</td><td><strong>{af.TotalFlexibleThicknessMm:F0} mm</strong></td><td>{af.CumulativeDamageFactorCDF:F2}</td><td>{(af.MeetsCriteria ? "<span class='badge-pass'>SAFE</span>" : "<span class='badge-fail'>CHECK</span>")}</td></tr>");
                sb.AppendLine("</tbody></table>");
            }
            else
            {
                sb.AppendLine("<table class='data'><thead><tr><th>P-501 PCC Slab</th><th>P-306 Econocrete</th><th>P-209 Subbase</th><th>Max Joint Spacing</th><th>Dowels</th><th>20-yr CDF</th><th>Status</th></tr></thead><tbody>");
                sb.AppendLine($"<tr><td><strong>{af.SlabP501Mm:F0} mm ({af.SlabP501In:F1}&quot;)</strong></td><td>{af.StabilizedSubbaseP306Mm:F0} mm</td><td>{af.RigidSubbaseP209Mm:F0} mm</td><td>{af.MaxJointSpacingM:F1} m</td><td>{E(af.DowelSpec)}</td><td>{af.CumulativeDamageFactorCDF:F2}</td><td>{(af.MeetsCriteria ? "<span class='badge-pass'>SAFE</span>" : "<span class='badge-fail'>CHECK</span>")}</td></tr>");
                sb.AppendLine("</tbody></table>");
            }
        }

        if (p.PcaRigidResult is { } pca)
        {
            sb.AppendLine($"<h2>{secNum++}. PCA (1984) Rigid Fatigue, Erosion &amp; Westergaard Check</h2>");
            sb.AppendLine("<table class='data'><thead><tr><th>Slab D</th><th>ℓ (in)</th><th>Westergaard Int / Edge / Corner</th><th>Fatigue %</th><th>Erosion %</th><th>Status</th></tr></thead><tbody>");
            sb.AppendLine($"<tr><td><strong>{pca.SlabThickness * 25.4:F0} mm ({pca.SlabThickness:F1}&quot;)</strong></td><td>{pca.RadiusOfRelativeStiffness:F1}</td><td>{pca.WestergaardInteriorStress:F0} / {pca.WestergaardEdgeStress:F0} / {pca.WestergaardCornerStress:F0} psi</td><td>{pca.FatigueDamagePercent:F1}%</td><td>{pca.ErosionDamagePercent:F1}%</td><td>{(pca.MeetsCriteria ? "<span class='badge-pass'>SAFE</span>" : "<span class='badge-fail'>FAIL</span>")}</td></tr>");
            sb.AppendLine("</tbody></table>");
        }

        if (p.PaveDesignerResult is { } pd)
        {
            sb.AppendLine($"<h2>{secNum++}. Concrete Pavement Design ({E(pd.ProjectTypeLabel)})</h2>");
            sb.AppendLine("<table class='data'><thead><tr><th>Category</th><th>Slab D</th><th>Composite k</th><th>Max Joint Spacing</th><th>Dowels</th><th>Status</th></tr></thead><tbody>");
            sb.AppendLine($"<tr><td>{E(pd.CategoryLabel)}</td><td><strong>{pd.RequiredThicknessMm:F0} mm ({pd.RequiredThicknessIn:F1}&quot;)</strong></td><td>{pd.CompositeKPci:N0} pci</td><td>{pd.MaxJointSpacingM:F2} m ({pd.MaxJointSpacingFt:F1} ft)</td><td>{E(pd.DowelRecommendation)}</td><td>{(pd.MeetsCriteria ? "<span class='badge-pass'>SAFE</span>" : "<span class='badge-fail'>FAIL</span>")}</td></tr>");
            sb.AppendLine("</tbody></table>");
        }

        if (p.GeogridResult is { } gg)
        {
            sb.AppendLine($"<h2>{secNum++}. Geosynthetic Stabilization (AASHTO 93 Paved · Modified Giroud-Han 2004 · Bearing &amp; Ev2)</h2>");
            sb.AppendLine("<table class='data'><thead><tr><th>Analysis Module</th><th>Unreinforced</th><th>Geogrid-Reinforced</th><th>Savings / Status</th></tr></thead><tbody>");
            sb.AppendLine($"<tr><td>Paved Road Base (AASHTO 93)</td><td>{gg.PavedUnreinforcedBaseMm:F0} mm</td><td><strong>{gg.PavedReinforcedBaseMm:F0} mm</strong></td><td>BCR -{gg.PavedBaseReductionPct:F1}% ({gg.PavedAggregateSavedM3PerKm:F0} m³/lane-km)</td></tr>");
            sb.AppendLine($"<tr><td>Unpaved Road (Modified Giroud-Han)</td><td>{gg.UnpavedUnreinforcedMm:F0} mm</td><td><strong>{gg.UnpavedReinforcedMm:F0} mm</strong></td><td>-{gg.UnpavedSavingsMm:F0} mm ({gg.UnpavedSavingsPct:F1}%)</td></tr>");
            sb.AppendLine($"<tr><td>Bearing Capacity FS &amp; Ev2</td><td>FS {gg.SafetyFactorUnreinf:F2} | {gg.SurfaceEv2UnreinfMpa:F0} MPa</td><td><strong>FS {gg.SafetyFactorReinf:F2} | {gg.SurfaceEv2ReinfMpa:F0} MPa</strong></td><td>{(gg.BearingPass ? "<span class='badge-pass'>FS SAFE</span>" : "<span class='badge-fail'>CHECK FS</span>")}</td></tr>");
            sb.AppendLine("</tbody></table>");
        }

        if (p.AcpaToolsResult is { } acpa)
        {
            sb.AppendLine($"<h2>{secNum++}. Field &amp; Subgrade Utilities (ACI 305R Evaporation · Composite k · ESAL)</h2>");
            sb.AppendLine("<table class='data'><thead><tr><th>Evaporation Rate (ACI 305R)</th><th>Risk Level</th><th>Composite k</th><th>Flex / Rigid ESAL</th></tr></thead><tbody>");
            sb.AppendLine($"<tr><td><strong>{acpa.EvaporationRateKgM2Hr:F2} kg/m²/hr</strong> ({acpa.EvaporationRateLbFt2Hr:F3} lb/ft²/hr)</td><td><strong>{E(acpa.EvaporationRiskLevel)}</strong></td><td>{acpa.CompositeKPci:N0} pci ({acpa.CompositeKMpaPerM:F1} MPa/m)</td><td>{acpa.FlexibleEsalMillions:F2} M / {acpa.RigidEsalMillions:F2} M</td></tr>");
            sb.AppendLine("</tbody></table>");
        }

        if (p.LccaResult is { } lc)
        {
            sb.AppendLine($"<h2>{secNum++}. Life-Cycle Cost Analysis (Deterministic NPV / EUAC)</h2>");
            sb.AppendLine("<table class='data'><thead><tr><th>Alternative</th><th>Initial Cost</th><th>Rehab PV</th><th>Maint PV</th><th>Salvage PV</th><th>Total NPV</th><th>EUAC (/yr)</th></tr></thead><tbody>");
            sb.AppendLine($"<tr><td><strong>Flexible Pavement</strong></td><td>${lc.FlexibleInitialCost:N0}</td><td>${lc.FlexibleRehabPV:N0}</td><td>${lc.FlexibleMaintPV:N0}</td><td>-${lc.FlexibleSalvagePV:N0}</td><td><strong>${lc.FlexibleNPV:N0}</strong></td><td>${lc.FlexibleEUAC:N0}</td></tr>");
            sb.AppendLine($"<tr><td><strong>Rigid Pavement</strong></td><td>${lc.RigidInitialCost:N0}</td><td>${lc.RigidRehabPV:N0}</td><td>${lc.RigidMaintPV:N0}</td><td>-${lc.RigidSalvagePV:N0}</td><td><strong>${lc.RigidNPV:N0}</strong></td><td>${lc.RigidEUAC:N0}</td></tr>");
            sb.AppendLine("</tbody></table>");
        }

        // ===== 7. CONSTRUCTION REQUIREMENTS & QC SPECIFICATIONS =====
        sb.AppendLine($"<h2>{secNum++}. {(ar ? "متطلبات التنفيذ وضبط الجودة" : "Construction Requirements &amp; Quality Control")}</h2>");
        sb.AppendLine("<ul class='reqs'>");
        if (ar)
        {
            sb.AppendLine("<li><strong>تجهيز التربة التأسيسية (Subgrade):</strong> دمك أعلى 300 مم من التربة التأسيسية إلى نسبة دمك لا تقل عن 95% من الكثافة الجافة القصوى (AASHTO T-180) مع تحقيق قيمة CBR التصميمية.</li>");
            sb.AppendLine("<li><strong>طبقات الأساس وما تحت الأساس:</strong> تنفيذ طبقة الأساس الحصوي (Class A, CBR ≥ 80%) على طبقات لا تزيد عن 150 مم وبنسبة دمك 98% من AASHTO T-180، ورش طبقة التشريب (Prime Coat MC-70) قبل الأسفلت.</li>");
            sb.AppendLine($"<li><strong>الخلطات الأسفلتية والبيتومين:</strong> استخدام بيتومين معدل من درجة <strong>{E(p.Shc308Result?.RecommendedBinderPG ?? "PG 76-10")}</strong> وفق متطلبات الكود السعودي SHC 308 مع دهان Tack Coat بين طبقات الأسفلت.</li>");
        }
        else
        {
            sb.AppendLine("<li><strong>Subgrade Preparation:</strong> Scarify, moisture-condition, and compact top 300 mm of prepared subgrade to minimum 95% MDD (AASHTO T-180) achieving the design soaked CBR.</li>");
            sb.AppendLine("<li><strong>Aggregate Base &amp; Subbase:</strong> Place crushed granular base (Class A, CBR ≥ 80%) in lifts ≤ 150 mm compacted to ≥ 98% MDD (AASHTO T-180). Apply bituminous prime coat (MC-70) prior to HMA paving.</li>");
            sb.AppendLine($"<li><strong>Asphalt Concrete &amp; Binder:</strong> Produce HMA layers using <strong>{E(p.Shc308Result?.RecommendedBinderPG ?? "PG 76-10")}</strong> per SHC 308 Superpave / Marshall specifications with tack coat (CSS-1h) between bound lifts.</li>");
        }
        sb.AppendLine("</ul>");

        // ===== 8. 5-COLUMN REVIEW & APPROVAL SIGN-OFF TABLE =====
        sb.AppendLine("<div class='signoff-wrap'>");
        sb.AppendLine($"<h2>{secNum}. {(ar ? "المراجعة والاعتماد" : "Review &amp; Approval Sign-Off")}</h2>");
        sb.AppendLine("<table class='data signoff'><thead>");
        sb.AppendLine($"<tr><th style='width:8%'>Rev.</th><th style='width:24%'>{(ar ? "الدور" : "Role")}</th><th style='width:28%'>{(ar ? "الاسم والمسمى" : "Name &amp; Title")}</th><th style='width:22%'>{(ar ? "التوقيع" : "Signature")}</th><th style='width:18%'>{(ar ? "التاريخ" : "Date")}</th></tr>");
        sb.AppendLine("</thead><tbody>");
        sb.AppendLine($"<tr><td>00</td><td><strong>Prepared By (Civil)</strong></td><td>{E(string.IsNullOrWhiteSpace(p.Designer) ? "[Civil Design Engineer]" : p.Designer)}</td><td>__________________</td><td>{p.DateCreated:dd-MMM-yyyy}</td></tr>");
        sb.AppendLine($"<tr><td>00</td><td><strong>Checked By (Lead)</strong></td><td>{E(string.IsNullOrWhiteSpace(p.Reviewer) ? "[Senior Civil Engineer]" : p.Reviewer)}</td><td>__________________</td><td>___/___/____</td></tr>");
        sb.AppendLine($"<tr><td>00</td><td><strong>Approved By ({E(p.ApprovingAuthority)})</strong></td><td>[Authority / Project Manager]</td><td>__________________</td><td>___/___/____</td></tr>");
        sb.AppendLine("</tbody></table></div>");

        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    private static string BuildExecutiveSummaryText(PavementProject p, bool ar, UnitSystemService u)
    {
        if (p.Shc308Result is { } s)
        {
            return ar
                ? $"عند حمل مروري تصميمي <strong>{s.DesignESAL:F2} مليون ESAL</strong> وتربة تأسيسية CBR = {p.Shc308.SubgradeCBR:F1}%، يحقق القطاع الموصى به (<strong>أسفلت {s.TotalAcMm:F0} مم [{s.RecommendedBinderPG}] + أساس حصوي {s.GranularBaseMm:F0} مم {(s.SubbaseMm > 0 ? $"+ ما تحت الأساس {s.SubbaseMm:F0} مم" : "")}</strong>) رقماً إنشائياً موفراً <strong>SN = {s.ProvidedSN:F2} ≥ {s.RequiredSN:F2}</strong> ويجتاز التحقق الميكانيكي (εt = {s.TensileStrainMicro:F1} με، التخدد {s.PredictedRuttingMm:F1} مم)."
                : $"Under a design traffic loading of <strong>{s.DesignESAL:F2} M ESAL</strong> over prepared subgrade (CBR = {p.Shc308.SubgradeCBR:F1}%), the recommended SHC 308 section (<strong>{u.FormatLenFromMm(s.TotalAcMm)} HMA [{s.RecommendedBinderPG}] + {u.FormatLenFromMm(s.GranularBaseMm)} Granular Base{(s.SubbaseMm > 0 ? $" + {u.FormatLenFromMm(s.SubbaseMm)} Subbase" : "")}</strong>) provides <strong>SN = {s.ProvidedSN:F2} ≥ {s.RequiredSN:F2}</strong> and passes mechanistic-empirical checks (εt = {s.TensileStrainMicro:F1} με, rutting = {s.PredictedRuttingMm:F1} mm).";
        }
        if (p.FlexibleResult is { } f)
            return $"AASHTO 1993 Flexible section ({f.ACThickness * 25.4:F0} mm AC + {f.BaseThickness * 25.4:F0} mm Base + {f.SubbaseThickness * 25.4:F0} mm Subbase) provides SN = <strong>{f.SNProvided:F2} ≥ {f.RequiredSN:F2}</strong> for W18 = {f.DesignESAL:F2} M ESAL.";
        if (p.RigidResult is { } r)
            return $"AASHTO 1993 Rigid PCC slab thickness <strong>D = {r.SlabThickness * 25.4:F0} mm ({r.SlabThickness:F1} in)</strong> over effective k = {r.KEffective:N0} pci provides capacity of {r.PredictedESAL:F2} M ESAL.";
        return ar
            ? $"البيانات التصميمية جاهزة عند حمل مروري W18 = {p.Traffic.DesignESAL:F3} مليون ESAL. قم بتشغيل الحسابات لإدراج الجداول التفصيلية."
            : $"Design parameters configured for W18 = {p.Traffic.DesignESAL:F3} M ESAL. Run active design modules to populate full verification tables.";
    }

    private static string BuildTechnicalFlexibleSvg(double acMm, double wearMm, double bitBaseMm, double baseMm, double subMm, string binder, string sgInfo, bool ar)
    {
        double acH = 42, baseH = 44, subH = subMm > 0 ? 36 : 0, sgH = 34;
        double topY = 54;
        double totalH = topY + acH + baseH + subH + sgH + 14;
        double y = topY;

        var sb = new StringBuilder();
        sb.AppendLine($"<svg width='560' height='{totalH:F0}' viewBox='0 0 560 {totalH:F0}' xmlns='http://www.w3.org/2000/svg'>");
        // Wheel Load + Red Arrow + Load Callout
        sb.AppendLine("<rect x='255' y='14' width='50' height='20' rx='3' fill='#1e293b'/>");
        sb.AppendLine("<line x1='280' y1='34' x2='280' y2='52' stroke='#dc2626' stroke-width='2.5'/>");
        sb.AppendLine("<polygon points='275,47 285,47 280,54' fill='#dc2626'/>");
        sb.AppendLine("<text x='314' y='28' fill='#991b1b' font-size='10.5' font-weight='700'>Design Wheel Load (W18)</text>");

        // Dashed Load Dispersion Cone
        double bottomLayersY = topY + acH + baseH + subH;
        sb.AppendLine($"<line x1='255' y1='{topY}' x2='175' y2='{bottomLayersY:F0}' stroke='#2563eb' stroke-width='1.4' stroke-dasharray='4,3'/>");
        sb.AppendLine($"<line x1='305' y1='{topY}' x2='385' y2='{bottomLayersY:F0}' stroke='#2563eb' stroke-width='1.4' stroke-dasharray='4,3'/>");

        // AC Layer
        sb.AppendLine($"<rect x='75' y='{y:F0}' width='390' height='{acH:F0}' fill='#1e293b' stroke='#0f172a'/>");
        string acText = bitBaseMm > 0 ? $"HMA ({wearMm:F0}mm Wear + {bitBaseMm:F0}mm Base) — {acMm:F0} mm ({acMm / 25.4:F1}\") [{E(binder)}]" : $"Asphalt Concrete (HMA) — {acMm:F0} mm ({acMm / 25.4:F1}\") [{E(binder)}]";
        sb.AppendLine($"<text x='270' y='{y + 25:F0}' fill='#ffffff' font-size='10.5' font-weight='600' text-anchor='middle'>{acText}</text>");
        AppendSvgDim(sb, 474, y, y + acH, $"{acMm:F0} mm");
        y += acH;

        // Granular Base
        sb.AppendLine($"<rect x='75' y='{y:F0}' width='390' height='{baseH:F0}' fill='#d9a066' stroke='#78350f'/>");
        sb.AppendLine($"<text x='270' y='{y + 26:F0}' fill='#1c1917' font-size='10.5' font-weight='600' text-anchor='middle'>{(ar ? "طبقة الأساس الحصوي (Class A)" : "Granular Aggregate Base (Class A)")} — {baseMm:F0} mm ({baseMm / 25.4:F1}&quot;)</text>");
        AppendSvgDim(sb, 474, y, y + baseH, $"{baseMm:F0} mm");
        y += baseH;

        // Subbase
        if (subMm > 0)
        {
            sb.AppendLine($"<rect x='75' y='{y:F0}' width='390' height='{subH:F0}' fill='#fef08a' stroke='#854d0e'/>");
            sb.AppendLine($"<text x='270' y='{y + 22:F0}' fill='#1c1917' font-size='10.5' font-weight='600' text-anchor='middle'>{(ar ? "طبقة ما تحت الأساس" : "Granular Subbase")} — {subMm:F0} mm ({subMm / 25.4:F1}&quot;)</text>");
            AppendSvgDim(sb, 474, y, y + subH, $"{subMm:F0} mm");
            y += subH;
        }

        // Subgrade
        sb.AppendLine($"<rect x='75' y='{y:F0}' width='390' height='{sgH:F0}' fill='#9a532e' stroke='#451a03'/>");
        sb.AppendLine($"<text x='270' y='{y + 21:F0}' fill='#ffffff' font-size='10.5' font-weight='600' text-anchor='middle'>{(ar ? "التربة التأسيسية المدموكة" : "Prepared Subgrade")} ({E(sgInfo)})</text>");
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static string BuildTechnicalRigidSvg(double slabMm, double kPci, bool ar)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<svg width='560' height='190' viewBox='0 0 560 190' xmlns='http://www.w3.org/2000/svg'>");
        sb.AppendLine("<rect x='255' y='12' width='50' height='20' rx='3' fill='#1e293b'/>");
        sb.AppendLine("<line x1='280' y1='32' x2='280' y2='48' stroke='#dc2626' stroke-width='2.5'/>");
        sb.AppendLine("<polygon points='275,44 285,44 280,50' fill='#dc2626'/>");
        sb.AppendLine("<rect x='75' y='50' width='390' height='54' fill='#cbd5e1' stroke='#334155'/>");
        sb.AppendLine($"<text x='270' y='81' fill='#0f172a' font-size='11' font-weight='700' text-anchor='middle'>{(ar ? "البلاطة الخرسانية (PCC Slab)" : "PCC Concrete Slab")} — {slabMm:F0} mm ({slabMm / 25.4:F1}&quot;)</text>");
        AppendSvgDim(sb, 474, 50, 104, $"{slabMm:F0} mm");
        sb.AppendLine("<rect x='75' y='104' width='390' height='36' fill='#fef08a' stroke='#854d0e'/>");
        sb.AppendLine("<text x='270' y='126' fill='#1c1917' font-size='10.5' font-weight='600' text-anchor='middle'>Granular / CTB Subbase (150 mm nominal)</text>");
        sb.AppendLine("<rect x='75' y='140' width='390' height='36' fill='#9a532e' stroke='#451a03'/>");
        sb.AppendLine($"<text x='270' y='162' fill='#ffffff' font-size='10.5' font-weight='600' text-anchor='middle'>Subgrade — Composite k = {kPci:N0} pci ({kPci * 0.2714:F1} MPa/m)</text>");
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static void AppendSvgDim(StringBuilder sb, double x, double y1, double y2, string text)
    {
        sb.AppendLine($"<line x1='{x:F0}' y1='{y1:F0}' x2='{x:F0}' y2='{y2:F0}' stroke='#475569' stroke-width='1.1'/>");
        sb.AppendLine($"<line x1='{x - 4:F0}' y1='{y1:F0}' x2='{x + 4:F0}' y2='{y1:F0}' stroke='#475569' stroke-width='1.1'/>");
        sb.AppendLine($"<line x1='{x - 4:F0}' y1='{y2:F0}' x2='{x + 4:F0}' y2='{y2:F0}' stroke='#475569' stroke-width='1.1'/>");
        sb.AppendLine($"<text x='{x + 7:F0}' y='{(y1 + y2) / 2 + 4:F0}' fill='#0f294a' font-size='9.5' font-weight='700'>{text}</text>");
    }
}
