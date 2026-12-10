using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using PavementDesignApp.Models;

namespace PavementDesignApp.Services;

/// <summary>
/// Exports comprehensive pavement design calculation reports to native PDF (pure C# PDF 1.4,
/// zero native dependencies for reliable single-file publishing) and styled print-ready HTML.
/// </summary>
public static class ReportExporter
{
    public static void ExportPdf(PavementProject project, string path)
    {
        var lines = BuildReportLines(project);
        byte[] pdfBytes = GenerateSimplePdf("Pavement Design Engineering Report", lines);
        File.WriteAllBytes(path, pdfBytes);
    }

    public static void ExportHtml(PavementProject project, string path)
    {
        project.Traffic.ComputeESAL();
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html><html lang='en'><head><meta charset='utf-8'>");
        sb.AppendLine($"<title>{WebUtility.HtmlEncode(project.ProjectName)} — Pavement Design Report</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("body{font-family:'Segoe UI',Arial,sans-serif;margin:32px;color:#1f2937;line-height:1.5;}");
        sb.AppendLine("h1{color:#3f51b5;border-bottom:2px solid #3f51b5;padding-bottom:8px;margin-bottom:4px;}");
        sb.AppendLine("h2{color:#00796b;margin-top:24px;border-bottom:1px solid #e5e7eb;padding-bottom:4px;}");
        sb.AppendLine(".meta{color:#6b7280;font-size:13px;margin-bottom:20px;}");
        sb.AppendLine("table{border-collapse:collapse;width:100%;margin:12px 0;}");
        sb.AppendLine("th,td{border:1px solid #d1d5db;padding:8px 12px;text-align:left;font-size:14px;}");
        sb.AppendLine("th{background:#f3f4f6;font-weight:600;}");
        sb.AppendLine(".badge-pass{color:#065f46;background:#d1fae5;padding:2px 8px;border-radius:4px;font-weight:600;}");
        sb.AppendLine(".badge-fail{color:#991b1b;background:#fee2e2;padding:2px 8px;border-radius:4px;font-weight:600;}");
        sb.AppendLine("ul{margin:8px 0 16px 20px;font-size:13px;}");
        sb.AppendLine("@media print{body{margin:16px;}}");
        sb.AppendLine("</style></head><body>");

        sb.AppendLine($"<h1>{WebUtility.HtmlEncode(project.ProjectName)}</h1>");
        sb.AppendLine($"<div class='meta'>Date: {project.DateCreated:yyyy-MM-dd} | Generated: {DateTime.Now:yyyy-MM-dd HH:mm} | Active Method: {project.Method}</div>");

        sb.AppendLine("<h2>1. Shared Traffic Summary</h2><table>");
        sb.AppendLine("<tr><th>Annual Truck Volume</th><th>Design Period</th><th>Growth Rate</th><th>Dir / Lane Dist</th><th>Truck Factor</th><th>Design W18</th></tr>");
        sb.AppendLine($"<tr><td>{project.Traffic.AnnualTruckVolume:N0} /yr</td><td>{project.Traffic.DesignPeriodYears} yrs</td><td>{project.Traffic.GrowthRate:F2}%</td><td>{project.Traffic.DirectionalDistribution:F0}% / {project.Traffic.LaneDistribution:F0}%</td><td>{project.Traffic.TruckFactor:F2}</td><td><strong>{project.Traffic.DesignESAL:F3} M ESAL</strong></td></tr>");
        sb.AppendLine("</table>");

        if (project.FlexibleResult is { } fl)
        {
            sb.AppendLine("<h2>2. AASHTO 1993 Flexible Pavement Design</h2><table>");
            sb.AppendLine("<tr><th>Required SN</th><th>Provided SN</th><th>AC Thickness</th><th>Base Thickness</th><th>Subbase Thickness</th><th>Capacity (W18)</th><th>Status</th></tr>");
            string badge = fl.MeetsCriteria ? "<span class='badge-pass'>PASS</span>" : "<span class='badge-fail'>FAIL</span>";
            sb.AppendLine($"<tr><td>{fl.RequiredSN:F2}</td><td>{fl.SNProvided:F2}</td><td>{fl.ACThickness:F1} in</td><td>{fl.BaseThickness:F1} in</td><td>{fl.SubbaseThickness:F1} in</td><td>{fl.PredictedESAL:F3} M</td><td>{badge}</td></tr></table>");
            AppendNotesHtml(sb, fl.Notes);
        }

        if (project.RigidResult is { } rg)
        {
            sb.AppendLine("<h2>3. AASHTO 1993 Rigid Pavement Design</h2><table>");
            sb.AppendLine("<tr><th>Slab Thickness D</th><th>Effective k</th><th>Design W18×Jsf</th><th>Capacity (W18×Jsf)</th><th>ΔPSI</th><th>Zr</th></tr>");
            sb.AppendLine($"<tr><td><strong>{rg.SlabThickness:F1} in</strong></td><td>{rg.KEffective:N0} pci</td><td>{rg.DesignESAL:F3} M</td><td>{rg.PredictedESAL:F3} M</td><td>{rg.DeltaPSI:F1}</td><td>{rg.Zr:F3}</td></tr></table>");
            AppendNotesHtml(sb, rg.Notes);
        }

        if (project.PcaRigidResult is { } pca)
        {
            sb.AppendLine("<h2>4. PCA / StreetPave Rigid Pavement Design</h2><table>");
            sb.AppendLine("<tr><th>Slab Thickness D</th><th>ℓ (in)</th><th>Interior / Edge / Corner Stress (psi)</th><th>Deflection</th><th>Fatigue Damage</th><th>Erosion Damage</th><th>Governing</th></tr>");
            sb.AppendLine($"<tr><td><strong>{pca.SlabThickness:F1} in</strong></td><td>{pca.RadiusOfRelativeStiffness:F2}</td><td>{pca.WestergaardInteriorStress:F0} / {pca.WestergaardEdgeStress:F0} / {pca.WestergaardCornerStress:F0}</td><td>{pca.WestergaardDeflectionMils:F1} mils</td><td>{pca.FatigueDamagePercent:F1}%</td><td>{pca.ErosionDamagePercent:F1}%</td><td>{WebUtility.HtmlEncode(pca.GoverningCriterion)}</td></tr></table>");
            AppendNotesHtml(sb, pca.Notes);
        }

        if (project.MepdgLiteResult is { } me)
        {
            sb.AppendLine("<h2>5. MEPDG Lite (Layered Elastic) Analysis</h2><table>");
            sb.AppendLine("<tr><th>Section (AC/Base/Sub)</th><th>εt (με)</th><th>εc (με)</th><th>Fatigue Life Nf</th><th>Rutting Life Nd</th><th>Cracking %</th><th>Total Rutting</th><th>Status</th></tr>");
            string badge = me.MeetsCriteria ? "<span class='badge-pass'>PASS</span>" : "<span class='badge-fail'>FAIL</span>";
            sb.AppendLine($"<tr><td>{me.ACThickness:F1}\" / {me.BaseThickness:F1}\" / {me.SubbaseThickness:F1}\"</td><td>{me.TensileStrainMicro:F1}</td><td>{me.CompressiveStrainMicro:F1}</td><td>{me.FatigueLifeESAL:F2} M</td><td>{me.RuttingLifeESAL:F2} M</td><td>{me.PredictedFatigueCrackingPct:F1}%</td><td>{me.PredictedTotalRuttingIn:F2} in</td><td>{badge}</td></tr></table>");
            AppendNotesHtml(sb, me.Notes);
        }

        if (project.LccaResult is { } lc)
        {
            sb.AppendLine("<h2>6. Life-Cycle Cost Analysis (LCCA)</h2><table>");
            sb.AppendLine("<tr><th>Alternative</th><th>Section</th><th>Initial Cost</th><th>Rehab PV</th><th>Maint PV</th><th>Salvage PV</th><th>Total NPV</th><th>EUAC (/yr)</th></tr>");
            sb.AppendLine($"<tr><td>Flexible</td><td>{lc.FlexibleACIn:F1}\" AC / {lc.FlexibleBaseIn:F1}\" Base / {lc.FlexibleSubbaseIn:F1}\" Sub</td><td>${lc.FlexibleInitialCost:N0}</td><td>${lc.FlexibleRehabPV:N0}</td><td>${lc.FlexibleMaintPV:N0}</td><td>-${lc.FlexibleSalvagePV:N0}</td><td><strong>${lc.FlexibleNPV:N0}</strong></td><td>${lc.FlexibleEUAC:N0}</td></tr>");
            sb.AppendLine($"<tr><td>Rigid</td><td>{lc.RigidSlabIn:F1}\" PCC Slab</td><td>${lc.RigidInitialCost:N0}</td><td>${lc.RigidRehabPV:N0}</td><td>${lc.RigidMaintPV:N0}</td><td>-${lc.RigidSalvagePV:N0}</td><td><strong>${lc.RigidNPV:N0}</strong></td><td>${lc.RigidEUAC:N0}</td></tr></table>");
            sb.AppendLine($"<p><strong>Recommended Alternative:</strong> {WebUtility.HtmlEncode(lc.RecommendedAlternative)} (NPV savings: <strong>${lc.NpvSavings:N0}</strong>)</p>");
            AppendNotesHtml(sb, lc.Notes);
        }

        sb.AppendLine("</body></html>");
        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }

    private static void AppendNotesHtml(StringBuilder sb, List<string> notes)
    {
        if (notes.Count == 0) return;
        sb.AppendLine("<ul>");
        foreach (string n in notes)
            sb.AppendLine($"<li>{WebUtility.HtmlEncode(n)}</li>");
        sb.AppendLine("</ul>");
    }

    private sealed record PdfLine(string Text, bool IsHeader = false, bool IsTitle = false);

    private static List<PdfLine> BuildReportLines(PavementProject project)
    {
        project.Traffic.ComputeESAL();
        var lines = new List<PdfLine>
        {
            new($"PAVEMENT DESIGN ENGINEERING REPORT — {project.ProjectName}", IsTitle: true),
            new($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm} | Active Method: {project.Method}"),
            new(""),
            new("1. TRAFFIC SUMMARY (SHARED)", IsHeader: true),
            new($"Annual Trucks: {project.Traffic.AnnualTruckVolume:N0}/yr | Period: {project.Traffic.DesignPeriodYears} yrs | Growth: {project.Traffic.GrowthRate:F2}%"),
            new($"Directional: {project.Traffic.DirectionalDistribution:F0}% | Lane: {project.Traffic.LaneDistribution:F0}% | Truck Factor: {project.Traffic.TruckFactor:F2}"),
            new($"Computed Design ESAL (W18): {project.Traffic.DesignESAL:F3} Million"),
            new("")
        };

        if (project.FlexibleResult is { } fl)
        {
            lines.Add(new("2. AASHTO 1993 FLEXIBLE PAVEMENT DESIGN", IsHeader: true));
            lines.Add(new($"Required SN: {fl.RequiredSN:F2} | Provided SN: {fl.SNProvided:F2} | Status: {(fl.MeetsCriteria ? "PASS" : "FAIL")}"));
            lines.Add(new($"Layers: AC = {fl.ACThickness:F1} in (a1={fl.ACoeffUsed:F2}), Base = {fl.BaseThickness:F1} in (a2*m2={fl.BaseEffectiveCoeff:F2}), Subbase = {fl.SubbaseThickness:F1} in (a3*m3={fl.SubbaseEffectiveCoeff:F2})"));
            lines.Add(new($"Design W18: {fl.DesignESAL:F3} M | Predicted Capacity: {fl.PredictedESAL:F3} M ESAL | Subgrade Mr: {fl.ResilientModulusUsed:N0} psi"));
            foreach (string note in fl.Notes) WrapAndAdd(lines, "  - " + note);
            lines.Add(new(""));
        }

        if (project.RigidResult is { } rg)
        {
            lines.Add(new("3. AASHTO 1993 RIGID PAVEMENT DESIGN", IsHeader: true));
            lines.Add(new($"Slab Thickness D: {rg.SlabThickness:F1} in | Effective k: {rg.KEffective:N0} pci | Zr: {rg.Zr:F3} | dPSI: {rg.DeltaPSI:F1}"));
            lines.Add(new($"Design W18*Jsf: {rg.DesignESAL:F3} M | Predicted Capacity: {rg.PredictedESAL:F3} M ESAL"));
            foreach (string note in rg.Notes) WrapAndAdd(lines, "  - " + note);
            lines.Add(new(""));
        }

        if (project.PcaRigidResult is { } pca)
        {
            lines.Add(new("4. PCA / STREETPAVE RIGID PAVEMENT DESIGN", IsHeader: true));
            lines.Add(new($"Slab Thickness D: {pca.SlabThickness:F1} in | Radius of Rel. Stiffness l: {pca.RadiusOfRelativeStiffness:F2} in | Governing: {pca.GoverningCriterion}"));
            lines.Add(new($"Westergaard Stresses: Interior {pca.WestergaardInteriorStress:F1} psi | Edge {pca.WestergaardEdgeStress:F1} psi | Corner {pca.WestergaardCornerStress:F1} psi | Defl {pca.WestergaardDeflectionMils:F1} mils"));
            lines.Add(new($"Fatigue Damage: {pca.FatigueDamagePercent:F1}% | Erosion Damage: {pca.ErosionDamagePercent:F1}% | Status: {(pca.MeetsCriteria ? "PASS" : "FAIL")}"));
            foreach (string note in pca.Notes) WrapAndAdd(lines, "  - " + note);
            lines.Add(new(""));
        }

        if (project.MepdgLiteResult is { } me)
        {
            lines.Add(new("5. MEPDG LITE (LAYERED ELASTIC) ANALYSIS", IsHeader: true));
            lines.Add(new($"Section: AC {me.ACThickness:F1} in / Base {me.BaseThickness:F1} in / Subbase {me.SubbaseThickness:F1} in | Status: {(me.MeetsCriteria ? "PASS" : "FAIL")} ({me.GoverningMode})"));
            lines.Add(new($"Critical Strains: Tensile et = {me.TensileStrainMicro:F1} microstrain | Compressive ec = {me.CompressiveStrainMicro:F1} microstrain | Defl = {me.SurfaceDeflectionMils:F1} mils"));
            lines.Add(new($"Allowable Life: Fatigue Nf = {me.FatigueLifeESAL:F2} M (D={me.FatigueDamageRatio:F2}) | Rutting Nd = {me.RuttingLifeESAL:F2} M (D={me.RuttingDamageRatio:F2})"));
            lines.Add(new($"Predicted Distress: Fatigue Cracking = {me.PredictedFatigueCrackingPct:F1}% | Total Rutting = {me.PredictedTotalRuttingIn:F2} in"));
            foreach (string note in me.Notes) WrapAndAdd(lines, "  - " + note);
            lines.Add(new(""));
        }

        if (project.LccaResult is { } lc)
        {
            lines.Add(new("6. LIFE-CYCLE COST ANALYSIS (LCCA)", IsHeader: true));
            lines.Add(new($"Total Paved Area: {lc.TotalAreaSqYd:N0} sq.yd | Recommended: {lc.RecommendedAlternative} (Saves ${lc.NpvSavings:N0} NPV)"));
            lines.Add(new($"Flexible: Initial ${lc.FlexibleInitialCost:N0} | Rehab PV ${lc.FlexibleRehabPV:N0} | Maint PV ${lc.FlexibleMaintPV:N0} | NPV ${lc.FlexibleNPV:N0} | EUAC ${lc.FlexibleEUAC:N0}/yr"));
            lines.Add(new($"Rigid:    Initial ${lc.RigidInitialCost:N0} | Rehab PV ${lc.RigidRehabPV:N0} | Maint PV ${lc.RigidMaintPV:N0} | NPV ${lc.RigidNPV:N0} | EUAC ${lc.RigidEUAC:N0}/yr"));
            foreach (string note in lc.Notes) WrapAndAdd(lines, "  - " + note);
            lines.Add(new(""));
        }

        if (project.FlexibleResult == null && project.RigidResult == null
            && project.PcaRigidResult == null && project.MepdgLiteResult == null && project.LccaResult == null)
        {
            lines.Add(new("No design calculations have been computed yet. Run Compute Design first."));
        }

        return lines;
    }

    private static void WrapAndAdd(List<PdfLine> lines, string text, int maxChars = 92)
    {
        string clean = SanitizeAscii(text);
        while (clean.Length > maxChars)
        {
            int split = clean.LastIndexOf(' ', maxChars);
            if (split <= 10) split = maxChars;
            lines.Add(new(clean[..split]));
            clean = "    " + clean[split..].TrimStart();
        }
        lines.Add(new(clean));
    }

    private static string SanitizeAscii(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (char ch in input)
        {
            sb.Append(ch switch
            {
                '—' or '–' => "-",
                '×' => "x",
                '≤' => "<=",
                '≥' => ">=",
                '≈' => "~",
                '→' => "->",
                'Δ' => "d",
                'ε' => "e",
                'μ' => "u",
                'ℓ' => "l",
                '₁' => "1",
                '₂' => "2",
                '₃' => "3",
                '₀' => "0",
                '·' => "*",
                _ when ch >= 32 && ch <= 126 => ch.ToString(),
                _ => " "
            });
        }
        return sb.ToString();
    }

    private static string EscapePdfString(string text)
        => SanitizeAscii(text).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

    /// <summary>Generates a valid multi-page PDF 1.4 document with Helvetica &amp; Helvetica-Bold.</summary>
    private static byte[] GenerateSimplePdf(string title, List<PdfLine> lines)
    {
        const double pageWidth = 612;  // US Letter
        const double pageHeight = 792;
        const double marginLeft = 48;
        const double marginTop = 744;
        const double marginBottom = 54;

        // Paginate
        var pages = new List<List<(PdfLine Line, double Y)>>();
        var currentPage = new List<(PdfLine, double)>();
        double y = marginTop;

        foreach (var line in lines)
        {
            double step = line.IsTitle ? 22 : line.IsHeader ? 18 : 13.5;
            if (y - step < marginBottom)
            {
                pages.Add(currentPage);
                currentPage = new();
                y = marginTop;
            }
            currentPage.Add((line, y));
            y -= step;
        }
        if (currentPage.Count > 0) pages.Add(currentPage);

        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true);

        var offsets = new List<long> { 0 }; // obj 0 placeholder

        void WriteAscii(string s) => bw.Write(Encoding.ASCII.GetBytes(s));

        WriteAscii("%PDF-1.4\n");

        // Object layout:
        // 1: Catalog
        // 2: Pages
        // 3: Font F1 (Helvetica)
        // 4: Font F2 (Helvetica-Bold)
        // For each page i (0..P-1):
        //   5 + 2*i: Page object
        //   6 + 2*i: Content stream object
        int pageCount = pages.Count;

        // Reserve object slots by writing in order 1..4+2*P
        offsets.Add(ms.Position);
        WriteAscii("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

        offsets.Add(ms.Position);
        var kids = new StringBuilder();
        for (int i = 0; i < pageCount; i++) kids.Append($"{5 + 2 * i} 0 R ");
        WriteAscii($"2 0 obj\n<< /Type /Pages /Kids [ {kids}] /Count {pageCount} >>\nendobj\n");

        offsets.Add(ms.Position);
        WriteAscii("3 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n");

        offsets.Add(ms.Position);
        WriteAscii("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>\nendobj\n");

        for (int i = 0; i < pageCount; i++)
        {
            int pageObjId = 5 + 2 * i;
            int contentObjId = 6 + 2 * i;

            var content = new StringBuilder();
            // Subtle header rule on page 1
            if (i == 0)
            {
                content.Append("0.25 0.32 0.71 rg 48 734 516 2 re f 0 0 0 rg\n");
            }

            foreach (var (line, lineY) in pages[i])
            {
                if (string.IsNullOrWhiteSpace(line.Text)) continue;
                string font = (line.IsTitle || line.IsHeader) ? "/F2" : "/F1";
                int size = line.IsTitle ? 14 : line.IsHeader ? 11 : 9;
                if (line.IsTitle) content.Append("0.25 0.32 0.71 rg ");
                else if (line.IsHeader) content.Append("0.00 0.47 0.42 rg ");
                else content.Append("0.12 0.16 0.22 rg ");

                content.Append(CultureInfo.InvariantCulture,
                    $"BT {font} {size} Tf {marginLeft:F1} {lineY:F1} Td ({EscapePdfString(line.Text)}) Tj ET\n");
            }

            // Footer
            content.Append(CultureInfo.InvariantCulture,
                $"0.45 0.45 0.45 rg BT /F1 8 Tf 48 28 Td ({EscapePdfString(title)} — Page {i + 1} of {pageCount}) Tj ET\n");

            byte[] streamBytes = Encoding.ASCII.GetBytes(content.ToString());

            offsets.Add(ms.Position);
            WriteAscii($"{pageObjId} 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {pageWidth} {pageHeight}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {contentObjId} 0 R >>\nendobj\n");

            offsets.Add(ms.Position);
            WriteAscii($"{contentObjId} 0 obj\n<< /Length {streamBytes.Length} >>\nstream\n");
            bw.Write(streamBytes);
            WriteAscii("\nendstream\nendobj\n");
        }

        long xrefPos = ms.Position;
        WriteAscii($"xref\n0 {offsets.Count}\n");
        WriteAscii("0000000000 65535 f \n");
        for (int i = 1; i < offsets.Count; i++)
            WriteAscii($"{offsets[i]:D10} 00000 n \n");

        WriteAscii($"trailer\n<< /Size {offsets.Count} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF\n");
        bw.Flush();
        return ms.ToArray();
    }
}
