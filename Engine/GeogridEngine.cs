using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// Geosynthetic Reinforcement Engine:
/// 1. Paved Road (AASHTO 1993) — Base Course Reduction (BCR) via Layer Coefficient Ratio (LCR) &amp; Traffic Benefit Ratio (TBR)
/// 2. Unpaved Road (Modified Giroud &amp; Han 2004) — Soft-subgrade haul road / working platform thickness design
/// 3. Bearing Capacity &amp; Plate Modulus (Ev2) — Subgrade stress spread, Factor of Safety, and Odemark Ev2 check
/// </summary>
public static class GeogridEngine
{
    public static readonly string[] ProductPresets =
    {
        "Biaxial Geogrid — Light (J = 0.35 m·N/°, LCR = 1.25)",
        "Biaxial Geogrid — Standard (J = 0.48 m·N/°, LCR = 1.35)",
        "Biaxial Geogrid — Heavy (J = 0.60 m·N/°, LCR = 1.45)",
        "Geocomposite Grid + Geotextile (J = 0.50 m·N/°, LCR = 1.38)"
    };

    public static void ApplyProductPreset(GeogridInputs inp, string preset)
    {
        inp.GeogridProduct = preset;
        if (preset.Contains("Light")) { inp.ApertureStabilityJ = 0.35; inp.LayerCoeffRatioLcr = 1.25; inp.TrafficBenefitRatioTbr = 2.5; }
        else if (preset.Contains("Heavy")) { inp.ApertureStabilityJ = 0.60; inp.LayerCoeffRatioLcr = 1.45; inp.TrafficBenefitRatioTbr = 4.0; }
        else if (preset.Contains("Geocomposite")) { inp.ApertureStabilityJ = 0.50; inp.LayerCoeffRatioLcr = 1.38; inp.TrafficBenefitRatioTbr = 3.5; }
        else { inp.ApertureStabilityJ = 0.48; inp.LayerCoeffRatioLcr = 1.35; inp.TrafficBenefitRatioTbr = 3.0; }
    }

    /// <summary>Iterative Giroud &amp; Han (2004) unpaved road base thickness (meters).</summary>
    public static double SolveGiroudHanMeters(double pKn, double tireKpa, double cbrSg, double cbrBase,
        double rutMm, double passesN, double jModulus, double nc)
    {
        double p = Math.Max(pKn, 5.0);
        double q = Math.Max(tireKpa, 100.0);
        double r = Math.Sqrt(p / (Math.PI * q)); // equivalent circular contact radius (m)
        double cu = 30.0 * Math.Max(cbrSg, 0.5); // undrained shear strength (kPa)

        // Base-to-subgrade modulus ratio RE capped at 5.0 per Giroud & Han (2004)
        double re = Math.Min(3.48 * Math.Pow(Math.Max(cbrBase, 10.0), 0.3) / Math.Max(cbrSg, 0.5), 5.0);
        double denomMod = 1.0 + 0.204 * (re - 1.0);

        // Rut depth factor (75 mm reference rut depth)
        double fs = 75.0;
        double rutFactor = Math.Clamp(rutMm / fs, 0.35, 1.5);
        double logN = Math.Log10(Math.Max(passesN, 1.0));
        double jClamp = Math.Clamp(jModulus, 0.0, 0.80);

        // Fixed-point iteration for h (m) using exact Giroud & Han (2004) Eq. (24)
        // including mobilization factor m = (s/fs) * (1 - 0.9 * exp(-(r/h)^2))
        double h = 0.35;
        for (int iter = 0; iter < 100; iter++)
        {
            double rOverH = r / Math.Max(h, 0.05);
            double mMobilized = rutFactor * (1.0 - 0.9 * Math.Exp(-rOverH * rOverH));
            double stressRatio = p / (Math.PI * r * r * Math.Max(mMobilized, 0.05) * nc * cu);
            double bracket = stressRatio > 1.0 ? Math.Sqrt(stressRatio) - 1.0 : 0.0;

            double numer = 0.868 + Math.Max(0.661 - 1.006 * jClamp * jClamp, 0.05) * Math.Pow(rOverH, 1.5) * logN;
            double hNext = (numer / denomMod) * bracket * r;
            hNext = Math.Clamp(hNext, 0.15, 2.00);
            if (Math.Abs(hNext - h) < 1e-4) { h = hNext; break; }
            h = 0.5 * (h + hNext);
        }
        return h;
    }

    public static GeogridResult Evaluate(GeogridInputs inp, FlexibleInputs flexInp, TrafficData traffic)
    {
        var r = new GeogridResult { ProductUsed = inp.GeogridProduct };
        traffic.ComputeESAL();
        double w18M = Math.Max(traffic.DesignESAL, 0.05);

        // ===== 1. NAUE PavedRoad — AASHTO 1993 Geogrid Base Stabilization =====
        double cbrSg = Math.Max(inp.SubgradeCbr, 0.5);
        double mrSgPsi = cbrSg <= 10.0 ? 1500.0 * cbrSg : 2555.0 * Math.Pow(cbrSg, 0.64);
        double zr = Aashto93.ZrFromReliability(flexInp.Reliability);
        double dPsi = Math.Max(flexInp.InitialServiceability - flexInp.TerminalServiceability, 0.5);

        r.PavedRequiredSN = Aashto93.SolveSN(w18M, zr, flexInp.StandardDeviation, dPsi, mrSgPsi);

        double d1In = Math.Max(inp.AcThicknessMm, 50.0) / 25.4;
        double snFromAc = flexInp.ACoeff * d1In;
        double remainingSn = Math.Max(r.PavedRequiredSN - snFromAc, 0.4);

        double a2m2 = Math.Max(flexInp.BaseCoeff * flexInp.BaseDrainage, 0.05);
        double lcr = Math.Clamp(inp.LayerCoeffRatioLcr, 1.0, 1.75);

        double d2UnreinfIn = Math.Max(remainingSn / a2m2, 6.0);
        double d2ReinfIn = Math.Max(remainingSn / (a2m2 * lcr), 4.0);

        r.PavedUnreinforcedBaseMm = Math.Ceiling((d2UnreinfIn * 25.4) / 10.0) * 10.0;
        r.PavedReinforcedBaseMm = Math.Ceiling((d2ReinfIn * 25.4) / 10.0) * 10.0;
        r.PavedBaseReductionPct = r.PavedUnreinforcedBaseMm > 0
            ? Math.Max(0, (r.PavedUnreinforcedBaseMm - r.PavedReinforcedBaseMm) / r.PavedUnreinforcedBaseMm * 100.0)
            : 0;
        // Aggregate volume saved per lane-km (3.65 m standard lane width)
        r.PavedAggregateSavedM3PerKm = Math.Max(0, (r.PavedUnreinforcedBaseMm - r.PavedReinforcedBaseMm) / 1000.0) * 3.65 * 1000.0;
        r.PavedExtendedLifeESAL = w18M * Math.Clamp(inp.TrafficBenefitRatioTbr, 1.0, 6.0);

        // ===== 2. NAUE UnpavedRoad — Modified Giroud-Han (2004) =====
        r.SubgradeCuKpa = 30.0 * cbrSg;
        double hUnreinfM = SolveGiroudHanMeters(inp.WheelLoadKn, inp.TirePressureKpa, cbrSg, inp.BaseCbr,
            inp.AllowableRutDepthMm, inp.UnpavedPassesN, jModulus: 0.0, nc: 3.14);
        double hReinfM = SolveGiroudHanMeters(inp.WheelLoadKn, inp.TirePressureKpa, cbrSg, inp.BaseCbr,
            inp.AllowableRutDepthMm, inp.UnpavedPassesN, jModulus: inp.ApertureStabilityJ, nc: 5.71);

        r.UnpavedUnreinforcedMm = Math.Ceiling((hUnreinfM * 1000.0) / 10.0) * 10.0;
        r.UnpavedReinforcedMm = Math.Ceiling((hReinfM * 1000.0) / 10.0) * 10.0;
        r.UnpavedSavingsMm = Math.Max(0, r.UnpavedUnreinforcedMm - r.UnpavedReinforcedMm);
        r.UnpavedSavingsPct = r.UnpavedUnreinforcedMm > 0 ? (r.UnpavedSavingsMm / r.UnpavedUnreinforcedMm) * 100.0 : 0;

        // ===== 3. Bearing Capacity & Plate Load Modulus Ev2 Check =====
        double hPlatM = Math.Max(inp.PlatformThicknessMm, 100.0) / 1000.0;
        double pKn = Math.Max(inp.WheelLoadKn, 5.0);
        double qKpa = Math.Max(inp.TirePressureKpa, 100.0);
        double rContact = Math.Sqrt(pKn / (Math.PI * qKpa));

        // Load-spread angle: unreinforced ~29 deg (tan = 0.55), geogrid-reinforced ~38 deg (tan = 0.78)
        double tanAlphaUnreinf = 0.55;
        double tanAlphaReinf = 0.78;

        r.StressAtSubgradeUnreinfKpa = pKn / (Math.PI * Math.Pow(rContact + hPlatM * tanAlphaUnreinf, 2.0));
        r.StressAtSubgradeReinfKpa = pKn / (Math.PI * Math.Pow(rContact + hPlatM * tanAlphaReinf, 2.0));

        r.UltimateBearingUnreinfKpa = 3.14 * r.SubgradeCuKpa;
        r.UltimateBearingReinfKpa = 5.71 * r.SubgradeCuKpa;

        r.SafetyFactorUnreinf = r.UltimateBearingUnreinfKpa / Math.Max(r.StressAtSubgradeUnreinfKpa, 0.1);
        r.SafetyFactorReinf = r.UltimateBearingReinfKpa / Math.Max(r.StressAtSubgradeReinfKpa, 0.1);

        // Equivalent Plate Load Modulus Ev2 (MPa) via Odemark two-layer surface modulus
        double ev2Sg = Math.Max(10.0 * cbrSg, 10.0); // typical Ev2_subgrade (MPa) ≈ 10 * CBR
        double ev2BaseUnreinf = Math.Min(3.48 * Math.Pow(Math.Max(inp.BaseCbr, 20.0), 0.3) * 10.0, 180.0);
        double ev2BaseReinf = ev2BaseUnreinf * 1.25; // confinement stiffness gain
        const double plateRadiusM = 0.15; // standard 300 mm plate

        r.SurfaceEv2UnreinfMpa = ComputeOdemarkEv2(ev2Sg, ev2BaseUnreinf, hPlatM, plateRadiusM);
        r.SurfaceEv2ReinfMpa = ComputeOdemarkEv2(ev2Sg, ev2BaseReinf, hPlatM, plateRadiusM);

        r.BearingPass = r.SafetyFactorReinf >= inp.TargetSafetyFactor;
        r.Ev2Pass = r.SurfaceEv2ReinfMpa >= inp.TargetEv2Mpa;

        r.Notes.Add($"Geogrid selected: {inp.GeogridProduct} | Subgrade CBR = {cbrSg:F1}% (cu = {r.SubgradeCuKpa:F0} kPa, Mr = {mrSgPsi:N0} psi).");
        r.Notes.Add($"[PavedRoad AASHTO] Required SN = {r.PavedRequiredSN:F2} (W18 = {w18M:F2}M, AC = {inp.AcThicknessMm:F0} mm) → Base reduced from {r.PavedUnreinforcedBaseMm:F0} mm to {r.PavedReinforcedBaseMm:F0} mm (BCR = {r.PavedBaseReductionPct:F1}%, saves {r.PavedAggregateSavedM3PerKm:F0} m³/lane-km) OR extended life = {r.PavedExtendedLifeESAL:F2}M ESAL.");
        r.Notes.Add($"[UnpavedRoad Modified Giroud-Han] P = {pKn:F0} kN, p = {qKpa:F0} kPa, rut = {inp.AllowableRutDepthMm:F0} mm, N = {inp.UnpavedPassesN:N0} → Thickness reduced from {r.UnpavedUnreinforcedMm:F0} mm to {r.UnpavedReinforcedMm:F0} mm (saves {r.UnpavedSavingsMm:F0} mm / {r.UnpavedSavingsPct:F1}%).");
        r.Notes.Add($"[Bearing & Ev2 @ h={inp.PlatformThicknessMm:F0} mm] Subgrade stress reduced {r.StressAtSubgradeUnreinfKpa:F1} → {r.StressAtSubgradeReinfKpa:F1} kPa | FS improved {r.SafetyFactorUnreinf:F2} → {r.SafetyFactorReinf:F2} (Target ≥ {inp.TargetSafetyFactor:F1}: {(r.BearingPass ? "PASS" : "FAIL")}) | Ev2 improved {r.SurfaceEv2UnreinfMpa:F0} → {r.SurfaceEv2ReinfMpa:F0} MPa (Target ≥ {inp.TargetEv2Mpa:F0}: {(r.Ev2Pass ? "PASS" : "FAIL")}).");
        return r;
    }

    private static double ComputeOdemarkEv2(double eSg, double eBase, double hM, double aM)
    {
        double he = 0.85 * hM * Math.Pow(eBase / Math.Max(eSg, 5.0), 1.0 / 3.0);
        double invE = (1.0 / eBase) * (1.0 - 1.0 / Math.Sqrt(1.0 + Math.Pow(hM / aM, 2.0)))
                    + (1.0 / eSg) * (1.0 / Math.Sqrt(1.0 + Math.Pow(he / aM, 2.0)));
        return 1.0 / Math.Max(invE, 1e-4);
    }
}
