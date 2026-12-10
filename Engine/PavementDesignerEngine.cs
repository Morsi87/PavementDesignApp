using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// PavementDesigner.org-aligned Concrete Pavement Design Engine:
/// 1. Parking Lots (ACI 330R-08 — Categories A-D)
/// 2. Streets &amp; Local Roads (ACPA StreetPave — Residential through Industrial)
/// 3. Intermodal &amp; Industrial Facilities (PCA Industrial — Heavy Forklifts, Reach Stackers, Container Yards)
/// Includes Composite k-value estimation, ACI/ACPA joint spacing, and dowel bar sizing.
/// </summary>
public static class PavementDesignerEngine
{
    public static readonly string[] CategoryPresets =
    {
        "Parking Cat A — Passenger Cars Only (ADTT 1)",
        "Parking Cat B — Shopping / Light Trucks (ADTT 25)",
        "Parking Cat C — Commercial / Bus & Delivery (ADTT 100)",
        "Parking Cat D — Heavy Truck Parking / Yard (ADTT 400)",
        "Street — Residential (ADTT 15)",
        "Street — Collector (ADTT 100)",
        "Street — Minor Arterial (ADTT 350)",
        "Street — Major Arterial / Industrial (ADTT 1000)",
        "Intermodal — Heavy Forklift (25 kip wheel, 120 psi)",
        "Intermodal — Straddle Carrier (35 kip wheel, 130 psi)",
        "Intermodal — Reach Stacker (55 kip wheel, 145 psi)"
    };

    public static readonly string[] SubbaseOptions =
    {
        "None (Direct on Prepared Subgrade)",
        "Granular Subbase (150 mm)",
        "Cement-Treated Base — CTB (150 mm)"
    };

    public static void ApplyPreset(PavementDesignerInputs inp, string preset)
    {
        inp.CategoryPreset = preset;
        if (preset.StartsWith("Parking Cat A")) { inp.ProjectType = PavementDesignerType.ParkingLot_ACI330; inp.DailyTrucksAdtt = 1; inp.Reliability = 80; inp.HasDowels = false; }
        else if (preset.StartsWith("Parking Cat B")) { inp.ProjectType = PavementDesignerType.ParkingLot_ACI330; inp.DailyTrucksAdtt = 25; inp.Reliability = 85; inp.HasDowels = false; }
        else if (preset.StartsWith("Parking Cat C")) { inp.ProjectType = PavementDesignerType.ParkingLot_ACI330; inp.DailyTrucksAdtt = 100; inp.Reliability = 85; inp.HasDowels = false; }
        else if (preset.StartsWith("Parking Cat D")) { inp.ProjectType = PavementDesignerType.ParkingLot_ACI330; inp.DailyTrucksAdtt = 400; inp.Reliability = 90; inp.HasDowels = true; }
        else if (preset.StartsWith("Street — Residential")) { inp.ProjectType = PavementDesignerType.StreetRoad_StreetPave; inp.DailyTrucksAdtt = 15; inp.Reliability = 80; inp.HasDowels = false; }
        else if (preset.StartsWith("Street — Collector")) { inp.ProjectType = PavementDesignerType.StreetRoad_StreetPave; inp.DailyTrucksAdtt = 100; inp.Reliability = 85; inp.HasDowels = false; }
        else if (preset.StartsWith("Street — Minor")) { inp.ProjectType = PavementDesignerType.StreetRoad_StreetPave; inp.DailyTrucksAdtt = 350; inp.Reliability = 90; inp.HasDowels = true; }
        else if (preset.StartsWith("Street — Major")) { inp.ProjectType = PavementDesignerType.StreetRoad_StreetPave; inp.DailyTrucksAdtt = 1000; inp.Reliability = 95; inp.HasDowels = true; }
        else if (preset.Contains("Forklift")) { inp.ProjectType = PavementDesignerType.Intermodal_Industrial; inp.HeavyWheelLoadKips = 25; inp.TirePressurePsi = 120; inp.TotalHeavyPasses = 100000; inp.Reliability = 90; inp.HasDowels = true; }
        else if (preset.Contains("Straddle")) { inp.ProjectType = PavementDesignerType.Intermodal_Industrial; inp.HeavyWheelLoadKips = 35; inp.TirePressurePsi = 130; inp.TotalHeavyPasses = 150000; inp.Reliability = 90; inp.HasDowels = true; }
        else if (preset.Contains("Reach Stacker")) { inp.ProjectType = PavementDesignerType.Intermodal_Industrial; inp.HeavyWheelLoadKips = 55; inp.TirePressurePsi = 145; inp.TotalHeavyPasses = 150000; inp.Reliability = 95; inp.HasDowels = true; }
    }

    /// <summary>PCA/ACPA correlation from subgrade CBR (%) + subbase boost to Composite k (pci).</summary>
    public static double ComputeCompositeK(double cbr, string subbaseType)
    {
        double c = Math.Clamp(cbr, 1.0, 40.0);
        // PCA subgrade k from CBR: k_sg ≈ 28.0 + 38.0 * CBR^0.65 (gives ~100 pci @ CBR 3, ~175 @ CBR 8, ~230 @ CBR 15)
        double kSg = Math.Clamp(28.0 + 38.0 * Math.Pow(c, 0.65), 50.0, 350.0);
        if (subbaseType.Contains("CTB")) return Math.Min(kSg * 1.95, 550.0);
        if (subbaseType.Contains("Granular")) return Math.Min(kSg * 1.30, 400.0);
        return kSg;
    }

    public static PavementDesignerResult Design(PavementDesignerInputs inp)
    {
        var r = new PavementDesignerResult
        {
            CategoryLabel = inp.CategoryPreset,
            ProjectTypeLabel = inp.ProjectType switch
            {
                PavementDesignerType.ParkingLot_ACI330 => "Parking Lot (ACI 330R-08)",
                PavementDesignerType.StreetRoad_StreetPave => "Street / Local Road (PCA Fatigue/Erosion)",
                _ => "Intermodal / Industrial (PCA Heavy Load)"
            }
        };

        double kComp = ComputeCompositeK(inp.SubgradeCbr, inp.SubbaseType);
        r.CompositeKPci = kComp;
        double sc = Math.Max(inp.FlexuralStrengthSc, 300.0);
        double ec = Math.Max(inp.ConcreteModulusEc, 2000000.0);
        const double mu = 0.15;

        // Reliability multiplier on flexural stress (ACPA StreetPave probabilistic adjustment)
        double relFactor = inp.Reliability >= 95 ? 1.12 : inp.Reliability >= 90 ? 1.07 : inp.Reliability >= 85 ? 1.03 : 1.00;
        double edgeFactor = inp.HasEdgeSupport ? 0.82 : 1.00;

        if (inp.ProjectType == PavementDesignerType.Intermodal_Industrial)
        {
            // Heavy industrial wheel load (Forklift / Straddle Carrier / Reach Stacker)
            double wheelLbs = Math.Max(inp.HeavyWheelLoadKips, 5.0) * 1000.0 * relFactor;
            double tirePsi = Math.Max(inp.TirePressurePsi, 60.0);
            double passes = Math.Max(inp.TotalHeavyPasses, 1000.0);

            double chosenD = 20.0;
            double bestFatigue = 0, bestStress = 0, bestSr = 0;
            bool found = false;

            for (double d = 6.0; d <= 20.0; d += 0.5)
            {
                var w = PcaRigidEngine.Westergaard(wheelLbs, tirePsi, d, ec, mu, kComp);
                // Industrial slabs typically governed by interior/edge load (doweled joints transfer ~35% load)
                double critStress = inp.HasDowels ? Math.Max(w.Interior, w.Edge * 0.72) : w.Edge * edgeFactor;
                double sr = critStress / sc;
                double nf = PcaRigidEngine.PcaAllowableFatigue(sr);
                double fatiguePct = double.IsInfinity(nf) ? 0.0 : (passes / nf) * 100.0;

                chosenD = d;
                bestFatigue = fatiguePct;
                bestStress = critStress;
                bestSr = sr;
                if (fatiguePct <= 100.0) { found = true; break; }
            }

            r.RequiredThicknessIn = chosenD;
            r.RequiredThicknessMm = Math.Ceiling((chosenD * 25.4) / 10.0) * 10.0;
            r.RadiusOfRelativeStiffnessIn = PcaRigidEngine.RadiusOfRelativeStiffness(ec, chosenD, mu, kComp);
            r.CriticalStressPsi = bestStress;
            r.StressRatio = bestSr;
            r.FatigueDamagePct = Math.Min(bestFatigue, 999.9);
            r.ErosionDamagePct = 0;
            r.GoverningCriterion = found ? "Industrial Wheel Fatigue" : "Exceeds 20 in";
            r.MeetsCriteria = found;
        }
        else
        {
            // Parking Lot (ACI 330R-08) or Street/Road (ACPA StreetPave) using PCA fatigue + erosion engine
            double adtt = Math.Max(inp.DailyTrucksAdtt, 1.0);
            bool isParking = inp.ProjectType == PavementDesignerType.ParkingLot_ACI330;

            var pcaInp = new PcaRigidInputs
            {
                ModulusRupture = sc,
                ConcreteModulus = ec,
                PoissonRatio = mu,
                SubgradeK = kComp,
                HasDowels = inp.HasDowels,
                HasConcreteShoulder = inp.HasEdgeSupport,
                LoadSafetyFactor = relFactor * (isParking ? 1.0 : 1.05),
                SingleAxleLoadKips = adtt <= 5 ? 12.0 : 18.0,
                TandemAxleLoadKips = adtt <= 5 ? 20.0 : 34.0,
                AnnualSingleAxles = adtt * 365.0 * 0.5 * 0.65,
                AnnualTandemAxles = adtt * 365.0 * 0.5 * 0.35,
                DesignPeriodYears = Math.Max(inp.DesignLifeYears, 10),
                GrowthRate = isParking ? 1.0 : 2.5
            };

            var pcaRes = PcaRigidEngine.Design(pcaInp);
            double minD = isParking && adtt <= 5 ? 4.0 : isParking ? 5.0 : 6.0;
            double dFinal = Math.Max(pcaRes.SlabThickness, minD);

            r.RequiredThicknessIn = dFinal;
            r.RequiredThicknessMm = Math.Ceiling((dFinal * 25.4) / 10.0) * 10.0;
            r.RadiusOfRelativeStiffnessIn = PcaRigidEngine.RadiusOfRelativeStiffness(ec, dFinal, mu, kComp);
            r.CriticalStressPsi = pcaRes.WestergaardEdgeStress;
            r.StressRatio = pcaRes.StressRatioSingle;
            r.FatigueDamagePct = pcaRes.FatigueDamagePercent;
            r.ErosionDamagePct = pcaRes.ErosionDamagePercent;
            r.GoverningCriterion = dFinal > pcaRes.SlabThickness ? $"Minimum Practical ({minD:F0} in)" : pcaRes.GoverningCriterion;
            r.MeetsCriteria = pcaRes.MeetsCriteria;
        }

        // ACI 330 / ACPA Joint Spacing Rule: max 24*D (21*D for thin <=5" slabs), capped at 15 ft (4.5 m)
        double mult = r.RequiredThicknessIn <= 5.0 ? 21.0 : 24.0;
        r.MaxJointSpacingFt = Math.Min(Math.Floor(r.RequiredThicknessIn * mult / 12.0 * 2.0) / 2.0, 15.0);
        r.MaxJointSpacingM = Math.Round(r.MaxJointSpacingFt * 0.3048, 2);

        // ACPA / ACI 330 Dowel Bar Sizing
        if (!inp.HasDowels && r.RequiredThicknessIn < 8.0)
            r.DowelRecommendation = "Aggregate interlock (no dowels required for D < 8 in)";
        else if (r.RequiredThicknessIn < 10.0)
            r.DowelRecommendation = "Ø 25 mm (1.0 in) × 450 mm @ 300 mm c/c";
        else if (r.RequiredThicknessIn < 12.0)
            r.DowelRecommendation = "Ø 32 mm (1.25 in) × 450 mm @ 300 mm c/c";
        else
            r.DowelRecommendation = "Ø 38 mm (1.50 in) × 450 mm @ 300 mm c/c";

        r.Notes.Add($"Project Type: {r.ProjectTypeLabel} | Category: {inp.CategoryPreset}.");
        r.Notes.Add($"Foundation: Subgrade CBR = {inp.SubgradeCbr:F1}% + {inp.SubbaseType} → Composite k = {kComp:N0} pci (ℓ = {r.RadiusOfRelativeStiffnessIn:F1} in).");
        r.Notes.Add($"Recommended PCC Slab Thickness: {r.RequiredThicknessMm:F0} mm ({r.RequiredThicknessIn:F1} in) | Governing: {r.GoverningCriterion}.");
        r.Notes.Add($"Jointing (ACI 330 / ACPA): Max square panel joint spacing = {r.MaxJointSpacingM:F2} m ({r.MaxJointSpacingFt:F1} ft) | Dowels: {r.DowelRecommendation}.");
        r.Notes.Add($"Stress & Damage: Critical stress = {r.CriticalStressPsi:F0} psi (SR = {r.StressRatio:F3}), Fatigue = {r.FatigueDamagePct:F1}%, Erosion = {r.ErosionDamagePct:F1}%.");
        return r;
    }
}
