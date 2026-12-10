using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// AASHTO 1993 Chapter 5 — Asphalt Concrete Overlay &amp; Rehabilitation Design
/// using Component Analysis (SNeff), Milling &amp; Fill deduction, and Future SNf deficiency.
/// </summary>
public static class OverlayEngine
{
    public static readonly string[] ConditionPresets =
    {
        "Good — Minor Cracking (a1_eff = 0.35, a2_eff = 0.12)",
        "Fair — Moderate Cracking (a1_eff = 0.25, a2_eff = 0.10)",
        "Poor — Alligator Cracking / Rutting (a1_eff = 0.15, a2_eff = 0.07)"
    };

    public static void ApplyConditionPreset(OverlayInputs inp, string preset)
    {
        inp.ConditionPreset = preset;
        if (preset.StartsWith("Good")) { inp.ExistingAcCoeff = 0.35; inp.ExistingBaseCoeff = 0.12; inp.ExistingSubbaseCoeff = 0.09; }
        else if (preset.StartsWith("Poor")) { inp.ExistingAcCoeff = 0.15; inp.ExistingBaseCoeff = 0.07; inp.ExistingSubbaseCoeff = 0.06; }
        else { inp.ExistingAcCoeff = 0.25; inp.ExistingBaseCoeff = 0.10; inp.ExistingSubbaseCoeff = 0.08; }
    }

    public static OverlayResult Design(OverlayInputs inp, TrafficData traffic)
    {
        var r = new OverlayResult();
        traffic.ComputeESAL();
        double w18M = Math.Max(traffic.DesignESAL, 0.05);

        double cbr = Math.Max(inp.SubgradeCbr, 2.0);
        double mrPsi = cbr <= 10.0 ? 1500.0 * cbr : 2555.0 * Math.Pow(cbr, 0.64);
        double zr = Aashto93.ZrFromReliability(inp.Reliability);
        double dPsi = Math.Clamp(inp.DeltaPsi, 0.5, 2.7);

        r.FutureRequiredSN = Aashto93.SolveSN(w18M, zr, inp.StandardDeviation, dPsi, mrPsi);

        // Effective SN after milling damaged surface lift
        double millMm = Math.Clamp(inp.MillingDepthMm, 0.0, inp.ExistingAcMm);
        double remAcMm = Math.Max(inp.ExistingAcMm - millMm, 0.0);
        r.MillingDepthMm = millMm;
        r.RemainingExistingAcMm = remAcMm;

        double snEff = (remAcMm / 25.4) * Math.Max(inp.ExistingAcCoeff, 0.05)
                     + (Math.Max(inp.ExistingBaseMm, 0) / 25.4) * Math.Max(inp.ExistingBaseCoeff, 0.02)
                     + (Math.Max(inp.ExistingSubbaseMm, 0) / 25.4) * Math.Max(inp.ExistingSubbaseCoeff, 0.02);
        r.ExistingEffectiveSN = snEff;

        double snOl = Math.Max(r.FutureRequiredSN - snEff, 0.0);
        r.OverlayRequiredSN = snOl;

        double aOl = Math.Max(inp.NewOverlayCoeff, 0.20);
        double reqOlInRaw = snOl / aOl;
        // Minimum practical lift: at least max(50 mm, milling depth) for functional restoration
        double minOlMm = Math.Max(50.0, millMm);
        double olMm = Math.Max(Math.Ceiling((reqOlInRaw * 25.4) / 10.0) * 10.0, minOlMm);

        r.RequiredOverlayMm = olMm;
        r.RequiredOverlayIn = olMm / 25.4;
        r.FinalProvidedSN = snEff + r.RequiredOverlayIn * aOl;
        r.StructuralAdequacyRatioPct = r.FutureRequiredSN > 0 ? Math.Min(snEff / r.FutureRequiredSN * 100.0, 150.0) : 100.0;
        r.MeetsCriteria = r.FinalProvidedSN + 1e-6 >= r.FutureRequiredSN;

        if (snOl <= 0.15)
            r.StrategyRecommendation = $"Functional Mill & Fill ({olMm:F0} mm HMA)";
        else if (olMm <= 140.0)
            r.StrategyRecommendation = $"Mill {millMm:F0} mm + {olMm:F0} mm Structural HMA Overlay";
        else
            r.StrategyRecommendation = $"Heavy Structural Overlay ({olMm:F0} mm) — Consider Full-Depth Reclamation";

        r.Notes.Add($"Future Traffic W18 = {w18M:F3} M ESAL | Subgrade CBR = {cbr:F1}% (Mr = {mrPsi:N0} psi) → Required SN_f = {r.FutureRequiredSN:F2}.");
        r.Notes.Add($"Existing section after milling {millMm:F0} mm: {remAcMm:F0} mm AC (a1={inp.ExistingAcCoeff:F2}) + {inp.ExistingBaseMm:F0} mm Base (a2={inp.ExistingBaseCoeff:F2}) + {inp.ExistingSubbaseMm:F0} mm Subbase (a3={inp.ExistingSubbaseCoeff:F2}) → SN_eff = {snEff:F2} ({r.StructuralAdequacyRatioPct:F0}% of SN_f).");
        r.Notes.Add($"Deficiency SN_ol = {snOl:F2} → New HMA Overlay = {olMm:F0} mm ({r.RequiredOverlayIn:F1} in, a_ol={aOl:F2}) → Final SN = {r.FinalProvidedSN:F2} ≥ {r.FutureRequiredSN:F2}.");
        r.Notes.Add($"Recommended Strategy: {r.StrategyRecommendation}.");
        return r;
    }
}
