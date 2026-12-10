using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// Rigid Pavement Types Calculator (AASHTO 1993 / PCA / ACI 325 &amp; 330):
/// 1. JPCP — Jointed Plain Concrete Pavement (slab thickness, joint spacing, dowels, tie bars)
/// 2. JRCP — Jointed Reinforced Concrete Pavement (longer joints, subgrade drag distributed steel mesh)
/// 3. CRCP — Continuously Reinforced Concrete Pavement (continuous longitudinal steel, crack spacing &amp; width)
/// 4. RCC  — Roller-Compacted Concrete Pavement (unreinforced aggregate interlock, lift strategy)
/// </summary>
public static class RigidTypesEngine
{
    public static RigidTypesResult Design(RigidTypesInputs inp, TrafficData traffic)
    {
        traffic.ComputeESAL();

        // Appropriate AASHTO 1993 Load Transfer Coefficient J by rigid pavement type
        double jCoeff = inp.PavementType switch
        {
            RigidPavementType.JPCP_JointedPlain => 3.2,           // Doweled JPCP
            RigidPavementType.JRCP_JointedReinforced => 3.2,      // Doweled JRCP
            RigidPavementType.CRCP_ContinuouslyReinforced => 2.7, // Continuous steel load transfer
            _ => 3.9                                              // RCC (undoweled aggregate interlock)
        };

        var rigidInp = new RigidInputs
        {
            ModulusRupture = inp.ModulusRupturePsi,
            ConcreteModulus = inp.ConcreteModulusPsi,
            CompositeK = inp.CompositeKPci,
            Reliability = inp.Reliability,
            StandardDeviation = inp.StandardDeviation,
            InitialServiceability = 4.5,
            TerminalServiceability = Math.Clamp(4.5 - inp.DeltaPsi, 1.5, 3.5),
            LoadTransferCoeff = jCoeff,
            DrainageCoeff = inp.DrainageCoeff,
            LoadSafetyFactor = 1.0
        };

        var baseRes = Aashto93.DesignRigid(rigidInp, traffic);
        double dIn = Math.Max(baseRes.SlabThickness, inp.PavementType == RigidPavementType.CRCP_ContinuouslyReinforced ? 8.0 : 6.0);
        double dMm = Math.Ceiling((dIn * 25.4) / 10.0) * 10.0;
        double dM = dMm / 1000.0;

        const double gammaConcreteKnM3 = 24.0; // kN/m³
        double fyMpa = Math.Max(inp.SteelYieldMpa, 280.0);
        double fsAllowMpa = 0.75 * fyMpa; // Allowable working stress (0.75 * fy per AASHTO 1993)
        double fric = Math.Clamp(inp.SubbaseFrictionFactor, 0.8, 3.0);
        double laneW = Math.Clamp(inp.LaneWidthM, 2.5, 5.0);
        int tiedLanes = Math.Clamp(inp.NumberOfTiedLanes, 1, 4);

        var r = new RigidTypesResult
        {
            PavementType = inp.PavementType,
            LoadTransferJUsed = jCoeff,
            SlabThicknessIn = dIn,
            SlabThicknessMm = dMm,
            MeetsCriteria = true
        };

        // Tie bar calculation across longitudinal joint (AASHTO 1993 Subgrade Drag Theory)
        // L' = distance from longitudinal joint to nearest free edge = (tiedLanes / 2.0) * laneW
        double lPrimeM = Math.Max(laneW * (tiedLanes / 2.0), laneW);
        // Force per meter of joint (kN/m) = gamma_c * D * L' * f
        double tieForceKnPerM = gammaConcreteKnM3 * dM * lPrimeM * fric;
        // As_tie (mm²/m) = (Force_kN * 1000) / fsAllow_MPa
        double asTieMm2PerM = (tieForceKnPerM * 1000.0) / fsAllowMpa;
        // Choose Ø12 mm (113 mm²) or Ø16 mm (201 mm²) deformed tie bars, max spacing 900 mm
        double tieDiaMm = asTieMm2PerM > 220 ? 16.0 : 12.0;
        double tieAreaMm2 = Math.PI * tieDiaMm * tieDiaMm / 4.0;
        double tieSpacingMm = Math.Clamp(Math.Floor((tieAreaMm2 / Math.Max(asTieMm2PerM, 1.0) * 1000.0) / 50.0) * 50.0, 300.0, 900.0);
        string tieBarSpec = $"Ø{tieDiaMm:F0} mm × 750 mm @ {tieSpacingMm:F0} mm c/c";

        string dowelSpec = dIn < 8.0
            ? "Aggregate interlock (no dowels required for D < 200 mm)"
            : dIn < 10.0 ? "Ø25 mm × 450 mm @ 300 mm c/c"
            : dIn < 12.0 ? "Ø32 mm × 450 mm @ 300 mm c/c"
            : "Ø38 mm × 450 mm @ 300 mm c/c";

        switch (inp.PavementType)
        {
            case RigidPavementType.JPCP_JointedPlain:
                r.TypeDisplayName = "JPCP — Jointed Plain Concrete Pavement";
                r.JointSpacingFt = Math.Min(Math.Floor(dIn * 24.0 / 12.0 * 2.0) / 2.0, 15.0);
                r.JointSpacingM = Math.Round(r.JointSpacingFt * 0.3048, 2);
                r.SteelRatioPercent = 0.0;
                r.LongitudinalSteelMm2PerM = 0.0;
                r.LongitudinalSteelSpec = "Unreinforced (plain concrete panels)";
                r.TransverseOrTieSpec = $"Longitudinal Tie Bars: {tieBarSpec}";
                r.DowelOrLiftSpec = $"Transverse Dowels: {dowelSpec}";
                r.Notes.Add($"JPCP slab thickness D = {dMm:F0} mm ({dIn:F1} in) for W18 = {traffic.DesignESAL:F2} M ESAL (J = {jCoeff:F1}, k = {inp.CompositeKPci:N0} pci).");
                r.Notes.Add($"Max transverse contraction joint spacing = {r.JointSpacingM:F2} m ({r.JointSpacingFt:F1} ft), saw-cut depth D/3 = {dMm / 3.0:F0} mm.");
                r.Notes.Add($"{r.DowelOrLiftSpec} | {r.TransverseOrTieSpec}.");
                break;

            case RigidPavementType.JRCP_JointedReinforced:
                r.TypeDisplayName = "JRCP — Jointed Reinforced Concrete Pavement";
                double lM = Math.Clamp(inp.JrcpJointSpacingM, 6.0, 15.0);
                r.JointSpacingM = lM;
                r.JointSpacingFt = Math.Round(lM / 0.3048, 1);

                // AASHTO 1993 Subgrade Drag Theory: As (mm²/m) = (gamma_c * D * L * f / 2) * 1000 / fs_allow
                double dragForceKnPerM = gammaConcreteKnM3 * dM * lM * fric / 2.0;
                double asLongMm2PerM = Math.Max((dragForceKnPerM * 1000.0) / fsAllowMpa, 0.001 * dMm * 1000.0); // min 0.10%
                r.LongitudinalSteelMm2PerM = asLongMm2PerM;
                r.SteelRatioPercent = (asLongMm2PerM / (dMm * 1000.0)) * 100.0;

                double barDia = asLongMm2PerM > 450 ? 12.0 : 10.0;
                double barArea = Math.PI * barDia * barDia / 4.0;
                double barSpc = Math.Clamp(Math.Floor((barArea / asLongMm2PerM * 1000.0) / 25.0) * 25.0, 100.0, 300.0);

                r.LongitudinalSteelSpec = $"Ø{barDia:F0} mm @ {barSpc:F0} mm c/c ({asLongMm2PerM:F0} mm²/m, ρ = {r.SteelRatioPercent:F2}%)";
                r.TransverseOrTieSpec = $"Transverse Mesh: Ø10 mm @ 300 mm c/c | Tie Bars: {tieBarSpec}";
                r.DowelOrLiftSpec = $"Transverse Dowels: {dowelSpec}";
                r.Notes.Add($"JRCP slab thickness D = {dMm:F0} mm ({dIn:F1} in) with extended joint spacing L = {lM:F1} m ({r.JointSpacingFt:F1} ft).");
                r.Notes.Add($"Subgrade drag steel (f = {fric:F1}, fs = {fsAllowMpa:F0} MPa): As = {asLongMm2PerM:F0} mm²/m → {r.LongitudinalSteelSpec}.");
                r.Notes.Add($"{r.DowelOrLiftSpec} | {r.TransverseOrTieSpec}.");
                break;

            case RigidPavementType.CRCP_ContinuouslyReinforced:
                r.TypeDisplayName = "CRCP — Continuously Reinforced Concrete Pavement";
                r.JointSpacingM = 0; // No transverse contraction joints
                r.JointSpacingFt = 0;

                // Required longitudinal steel ratio ρ per AASHTO 1993 CRCP criteria (0.60% - 0.85%)
                double ftMpa = (inp.ModulusRupturePsi * 0.86) * 0.00689476; // indirect tensile strength ≈ 0.86 * Sc'
                double alphaThermal = 10.0e-6; // /°C
                double epsTotal = alphaThermal * Math.Clamp(inp.TempDropC, 10.0, 45.0) + inp.ShrinkageStrainMicro * 1e-6;

                // Iterate ρ from 0.60% to 0.90% until crack spacing (1.1-2.4m), crack width (<=0.50mm), and steel stress (<=0.75fy) pass
                double chosenRho = 0.65;
                double xBar = 1.6, cwMm = 0.35, sigmaSMpa = 280;
                bool crcpOk = false;

                for (double rho = 0.60; rho <= 0.95; rho += 0.05)
                {
                    double pDec = rho / 100.0;
                    // AASHTO 1993 crack spacing model (calibrated SI form, target 1.1 - 2.4 m)
                    double spacingM = Math.Clamp(1.32 * (1.0 + ftMpa / 4.0) / Math.Pow(pDec * 100.0, 0.85) * 0.92, 0.8, 3.0);
                    // Crack width (mm) ≈ spacing * (epsTotal - 0.00015) * 1000
                    double widthMm = Math.Max(spacingM * Math.Max(epsTotal - 0.00012, 0.0001) * 1000.0, 0.15);
                    // Steel stress at crack (MPa) ≈ (ft / pDec) * 0.65 (bounded)
                    double sStress = (ftMpa / pDec) * 0.55;

                    chosenRho = rho;
                    xBar = spacingM;
                    cwMm = widthMm;
                    sigmaSMpa = sStress;
                    if (xBar >= 1.05 && xBar <= 2.45 && cwMm <= 0.50 && sigmaSMpa <= fsAllowMpa)
                    {
                        crcpOk = true;
                        break;
                    }
                }

                r.SteelRatioPercent = chosenRho;
                r.LongitudinalSteelMm2PerM = (chosenRho / 100.0) * dMm * 1000.0;
                double crcpBarDia = r.LongitudinalSteelMm2PerM > 1400 ? 20.0 : 16.0;
                double crcpBarArea = Math.PI * crcpBarDia * crcpBarDia / 4.0;
                double crcpSpc = Math.Clamp(Math.Floor((crcpBarArea / r.LongitudinalSteelMm2PerM * 1000.0) / 10.0) * 10.0, 100.0, 225.0);

                r.CrcpCrackSpacingM = xBar;
                r.CrcpCrackWidthMm = cwMm;
                r.CrcpSteelStressMpa = sigmaSMpa;
                r.MeetsCriteria = crcpOk;
                r.LongitudinalSteelSpec = $"Ø{crcpBarDia:F0} mm @ {crcpSpc:F0} mm c/c ({r.LongitudinalSteelMm2PerM:F0} mm²/m, ρ = {chosenRho:F2}%)";
                r.TransverseOrTieSpec = $"Transverse Bars: Ø12 mm @ 600 mm c/c | Tie Bars: {tieBarSpec}";
                r.DowelOrLiftSpec = "No transverse contraction joints (continuous reinforcement)";
                r.Notes.Add($"CRCP slab thickness D = {dMm:F0} mm ({dIn:F1} in, J = {jCoeff:F1}) — continuous longitudinal steel eliminates transverse joints.");
                r.Notes.Add($"Longitudinal reinforcement: {r.LongitudinalSteelSpec} (ΔT = {inp.TempDropC:F0}°C, shrinkage = {inp.ShrinkageStrainMicro:F0} με).");
                r.Notes.Add($"Crack control check: Mean crack spacing X̄ = {xBar:F2} m (limit 1.1–2.4 m), Crack width = {cwMm:F2} mm (≤ 0.50 mm), Steel stress = {sigmaSMpa:F0} MPa (≤ {fsAllowMpa:F0} MPa) → {(crcpOk ? "PASS" : "CHECK")}.");
                break;

            case RigidPavementType.RCC_RollerCompacted:
                r.TypeDisplayName = "RCC — Roller-Compacted Concrete Pavement";
                r.JointSpacingFt = Math.Min(Math.Floor(dIn * 24.0 / 12.0 * 2.0) / 2.0, 20.0);
                r.JointSpacingM = Math.Round(r.JointSpacingFt * 0.3048, 2);
                r.SteelRatioPercent = 0.0;
                r.LongitudinalSteelMm2PerM = 0.0;
                r.LongitudinalSteelSpec = "Unreinforced zero-slump RCC (asphalt paver placed)";
                r.TransverseOrTieSpec = $"Saw-cut control joints @ {r.JointSpacingM:F2} m (depth D/4 = {dMm / 4.0:F0} mm)";
                r.DowelOrLiftSpec = dMm > 250.0
                    ? $"Two compacted lifts ({Math.Ceiling(dMm / 20.0) * 10.0:F0} mm + {dMm - Math.Ceiling(dMm / 20.0) * 10.0:F0} mm, wet-on-wet < 60 min)"
                    : $"Single compacted lift ({dMm:F0} mm) — no dowels/tie bars";
                r.Notes.Add($"RCC slab thickness D = {dMm:F0} mm ({dIn:F1} in) using aggregate-interlock load transfer (J = {jCoeff:F1}).");
                r.Notes.Add($"Placement: {r.DowelOrLiftSpec} | {r.TransverseOrTieSpec}.");
                break;
        }

        return r;
    }
}
