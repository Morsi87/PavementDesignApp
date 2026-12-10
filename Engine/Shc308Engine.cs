using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// Saudi Highway Code SHC 308 — Pavement Design (Empirical AASHTO 1993 + Mechanistic-Empirical Verification).
/// Includes axle-load LEF computation (fourth-power law), KSA PG binder selection, metric (mm) layer rounding
/// per SHC 308 catalogue minimums, and multi-layer elastic (MEPDG Lite) fatigue/rutting verification.
/// </summary>
public static class Shc308Engine
{
    public static readonly string[] VehiclePresets =
    {
        "20-ton 2-Axle Single Unit (7t + 13t)",
        "20-ton 3-Axle Truck (6t + 14t Tandem)",
        "40-ton 5-Axle Semi-Trailer (6t + 17t + 17t)",
        "Light Passenger Vehicles / Parking (1t + 1t)"
    };

    public static readonly string[] KsaRegions =
    {
        "Central (Riyadh) — PG 76-10",
        "Western (Jeddah / Makkah) — PG 76-10",
        "Eastern (Dammam / Jubail) — PG 76-10",
        "Northern (Tabuk / Hail) — PG 70-16",
        "Southern Highlands (Abha / Taif) — PG 64-10"
    };

    public static readonly string[] FacilityClasses =
    {
        "Arterial / Industrial Access",
        "Expressway / Major Highway",
        "Collector / Local Street",
        "Heavy Truck Parking / Yard",
        "Light Passenger Parking Area"
    };

    public static void ApplyVehiclePreset(Shc308Inputs inp, string preset)
    {
        inp.VehiclePreset = preset;
        if (preset.Contains("2-Axle"))
        {
            inp.FrontAxleTons = 7.0;
            inp.RearAxleTons = 13.0;
            inp.RearIsTandem = false;
            inp.ThirdAxleTons = 0.0;
        }
        else if (preset.Contains("3-Axle"))
        {
            inp.FrontAxleTons = 6.0;
            inp.RearAxleTons = 14.0;
            inp.RearIsTandem = true;
            inp.ThirdAxleTons = 0.0;
        }
        else if (preset.Contains("5-Axle"))
        {
            inp.FrontAxleTons = 6.0;
            inp.RearAxleTons = 17.0;
            inp.RearIsTandem = true;
            inp.ThirdAxleTons = 17.0;
        }
        else // Light passenger vehicles
        {
            inp.FrontAxleTons = 1.0;
            inp.RearAxleTons = 1.0;
            inp.RearIsTandem = false;
            inp.ThirdAxleTons = 0.0;
        }
    }

    /// <summary>AASHTO / SHC 308 Load Equivalency Factor (fourth-power law, metric tons).</summary>
    public static double AxleLef(double loadTons, bool isTandem)
    {
        if (loadTons <= 0) return 0;
        double refTons = isTandem ? 15.1 : 8.16; // 18 kip = 8.16 t (single), 33.2 kip = 15.1 t (tandem)
        return Math.Pow(loadTons / refTons, 4.0);
    }

    public static string ExtractPgGrade(string region)
    {
        int idx = region.IndexOf("PG ", StringComparison.OrdinalIgnoreCase);
        return idx >= 0 ? region[idx..].Trim() : "PG 76-10";
    }

    public static Shc308Result Design(Shc308Inputs inp, TrafficData sharedTraffic)
    {
        var r = new Shc308Result
        {
            RecommendedBinderPG = ExtractPgGrade(inp.Region)
        };

        // 1. Axle-Load Equivalency & Traffic ESAL (W18)
        r.FrontAxleLEF = AxleLef(inp.FrontAxleTons, isTandem: false);
        r.RearAxleLEF = AxleLef(inp.RearAxleTons, isTandem: inp.RearIsTandem);
        r.ThirdAxleLEF = inp.ThirdAxleTons > 0 ? AxleLef(inp.ThirdAxleTons, isTandem: true) : 0;
        r.TruckFactor = Math.Max(r.FrontAxleLEF + r.RearAxleLEF + r.ThirdAxleLEF, 0.0005);

        int years = Math.Max(inp.DesignPeriodYears, 1);
        double g = inp.GrowthRate / 100.0;
        r.GrowthFactor = Math.Abs(g) > 1e-9 ? (Math.Pow(1 + g, years) - 1.0) / g : years;

        double annualTrucks = Math.Max(inp.ADTT, 1) * 365.0;
        double dd = Math.Clamp(inp.DirectionalDistribution, 1, 100) / 100.0;
        double dl = Math.Clamp(inp.LaneDistribution, 1, 100) / 100.0;
        r.DesignESAL = (annualTrucks * r.GrowthFactor * dd * dl * r.TruckFactor) / 1e6;

        // Sync shared TrafficData so AASHTO 93 / MEPDG / LCCA stay aligned
        sharedTraffic.AnnualTruckVolume = annualTrucks;
        sharedTraffic.DesignPeriodYears = years;
        sharedTraffic.GrowthRate = inp.GrowthRate;
        sharedTraffic.DirectionalDistribution = inp.DirectionalDistribution;
        sharedTraffic.LaneDistribution = inp.LaneDistribution;
        sharedTraffic.TruckFactor = Math.Round(r.TruckFactor, 4);
        sharedTraffic.ComputeESAL();

        // 2. Empirical Design (AASHTO 1993 Structural Number per SHC 308)
        // KSA subgrade resilient modulus correlation: Mr (psi) = 1500 * CBR (for CBR <= 10),
        // Shell/AASHTO conservative cap for CBR > 10: Mr = 2555 * CBR^0.64
        double cbr = Math.Max(inp.SubgradeCBR, 2.0);
        double mrSubgrade = cbr <= 10.0 ? 1500.0 * cbr : 2555.0 * Math.Pow(cbr, 0.64);
        r.SubgradeMrPsi = mrSubgrade;

        var flexInputs = new FlexibleInputs
        {
            SubgradeCBR = cbr,
            ResilientModulus = mrSubgrade,
            Reliability = inp.Reliability,
            StandardDeviation = inp.StandardDeviation,
            InitialServiceability = 4.2,
            TerminalServiceability = inp.FacilityClass.Contains("Expressway") ? 2.5 : 2.0,
            ACoeff = 0.44,
            BaseCoeff = 0.14,
            SubbaseCoeff = 0.11,
            BaseDrainage = 1.0,
            SubbaseDrainage = 1.0
        };

        var emp = Aashto93.DesignFlexible(flexInputs, sharedTraffic);
        r.RequiredSN = emp.RequiredSN;

        // Apply SHC 308 metric rounding (10 mm increments) and minimum practical KSA layer thicknesses
        bool isLightParking = inp.FacilityClass.Contains("Light Passenger");
        double minAcMm = isLightParking ? 50.0 : (r.DesignESAL >= 3.0 ? 150.0 : r.DesignESAL >= 0.5 ? 110.0 : 80.0);
        double minBaseMm = isLightParking ? 150.0 : 200.0;

        double acMm = Math.Max(Math.Ceiling((emp.ACThickness * 25.4) / 10.0) * 10.0, minAcMm);
        double baseMm = Math.Max(Math.Ceiling((emp.BaseThickness * 25.4) / 10.0) * 10.0, minBaseMm);
        double subbaseMm = emp.SubbaseThickness > 0
            ? Math.Max(Math.Ceiling((emp.SubbaseThickness * 25.4) / 10.0) * 10.0, 150.0)
            : 0.0;

        // Split AC into Wearing Course (50-60 mm) + Bituminous Base Course per SHC 308
        if (acMm >= 110.0)
        {
            r.WearingCourseMm = 50.0;
            r.BituminousBaseMm = acMm - 50.0;
        }
        else
        {
            r.WearingCourseMm = acMm;
            r.BituminousBaseMm = 0.0;
        }

        // 3. Mechanistic-Empirical Verification (MEPDG Lite Multi-Layer Elastic)
        // Auto-verify and bump AC thickness if mechanistic fatigue/rutting check fails
        MepdgLiteResult meRes;
        for (int iter = 0; iter < 12; iter++)
        {
            var meInp = new MepdgLiteInputs
            {
                ACThickness = acMm / 25.4,
                ACModulus = inp.ACModulusPsi,
                BaseThickness = baseMm / 25.4,
                BaseModulus = inp.BaseModulusPsi,
                SubbaseThickness = subbaseMm / 25.4,
                SubbaseModulus = inp.SubbaseModulusPsi,
                SubgradeModulus = mrSubgrade,
                Reliability = inp.Reliability
            };
            meRes = MepdgLiteEngine.Analyze(meInp, sharedTraffic);

            double provSn = (acMm / 25.4) * 0.44 + (baseMm / 25.4) * 0.14 + (subbaseMm / 25.4) * 0.11;
            if (meRes.MeetsCriteria && provSn + 1e-6 >= r.RequiredSN)
                break;

            if (provSn < r.RequiredSN || !meRes.MeetsCriteria)
            {
                if (meRes.RuttingDamageRatio > meRes.FatigueDamageRatio && subbaseMm < 300)
                    subbaseMm = subbaseMm == 0 ? 150.0 : subbaseMm + 50.0;
                else
                    acMm += 10.0;
            }
        }

        // Re-split AC after any ME adjustment
        if (acMm >= 110.0)
        {
            r.WearingCourseMm = 50.0;
            r.BituminousBaseMm = acMm - 50.0;
        }
        else
        {
            r.WearingCourseMm = acMm;
            r.BituminousBaseMm = 0.0;
        }

        r.TotalAcMm = acMm;
        r.GranularBaseMm = baseMm;
        r.SubbaseMm = subbaseMm;
        r.TotalAcIn = acMm / 25.4;
        r.GranularBaseIn = baseMm / 25.4;
        r.SubbaseIn = subbaseMm / 25.4;
        r.ProvidedSN = r.TotalAcIn * 0.44 + r.GranularBaseIn * 0.14 + r.SubbaseIn * 0.11;

        var finalMeInp = new MepdgLiteInputs
        {
            ACThickness = r.TotalAcIn,
            ACModulus = inp.ACModulusPsi,
            BaseThickness = r.GranularBaseIn,
            BaseModulus = inp.BaseModulusPsi,
            SubbaseThickness = r.SubbaseIn,
            SubbaseModulus = inp.SubbaseModulusPsi,
            SubgradeModulus = mrSubgrade,
            Reliability = inp.Reliability
        };
        var finalMe = MepdgLiteEngine.Analyze(finalMeInp, sharedTraffic);

        r.TensileStrainMicro = finalMe.TensileStrainMicro;
        r.CompressiveStrainMicro = finalMe.CompressiveStrainMicro;
        r.FatigueLifeESAL = finalMe.FatigueLifeESAL;
        r.RuttingLifeESAL = finalMe.RuttingLifeESAL;
        r.FatigueDamageRatio = finalMe.FatigueDamageRatio;
        r.RuttingDamageRatio = finalMe.RuttingDamageRatio;
        r.PredictedRuttingMm = finalMe.PredictedTotalRuttingIn * 25.4;
        r.PredictedCrackingPct = finalMe.PredictedFatigueCrackingPct;

        r.EmpiricalPass = r.ProvidedSN + 1e-6 >= r.RequiredSN;
        r.MechanisticPass = finalMe.MeetsCriteria;
        r.MeetsCriteria = r.EmpiricalPass && r.MechanisticPass;

        r.Notes.Add($"SHC 308 Climate / Binder: {inp.Region} → Recommended Asphalt Binder: {r.RecommendedBinderPG}.");
        r.Notes.Add($"Axle LEF (4th-power): Front ({inp.FrontAxleTons:F1}t single) = {r.FrontAxleLEF:F3}, Rear ({inp.RearAxleTons:F1}t {(inp.RearIsTandem ? "tandem" : "single")}) = {r.RearAxleLEF:F3}" + (r.ThirdAxleLEF > 0 ? $", 3rd ({inp.ThirdAxleTons:F1}t tandem) = {r.ThirdAxleLEF:F3}" : "") + $" → Truck Factor = {r.TruckFactor:F3} ESAL/truck.");
        r.Notes.Add($"Traffic ({inp.ADTT:N0} veh/day, {years} yrs, {inp.GrowthRate:F1}% growth, GF={r.GrowthFactor:F2}): Design W18 = {r.DesignESAL:F3} M ESAL.");
        r.Notes.Add($"Subgrade CBR = {cbr:F1}% → Mr = {mrSubgrade:N0} psi | Empirical SN required = {r.RequiredSN:F2}, provided = {r.ProvidedSN:F2} ({(r.EmpiricalPass ? "PASS" : "FAIL")}).");
        r.Notes.Add($"Recommended SHC 308 Section: Wearing {r.WearingCourseMm:F0} mm" + (r.BituminousBaseMm > 0 ? $" + Bit. Base {r.BituminousBaseMm:F0} mm" : "") + $" (Total AC {r.TotalAcMm:F0} mm / {r.TotalAcIn:F1} in) | Granular Base {r.GranularBaseMm:F0} mm ({r.GranularBaseIn:F1} in)" + (r.SubbaseMm > 0 ? $" | Subbase {r.SubbaseMm:F0} mm ({r.SubbaseIn:F1} in)." : " | Subbase: Not Required."));
        r.Notes.Add($"MEPDG Lite Verification: εt = {r.TensileStrainMicro:F1} με (Nf = {r.FatigueLifeESAL:F2} M), εc = {r.CompressiveStrainMicro:F1} με (Nd = {r.RuttingLifeESAL:F2} M), Rutting = {r.PredictedRuttingMm:F1} mm, Cracking = {r.PredictedCrackingPct:F1}% ({(r.MechanisticPass ? "PASS" : "FAIL")}).");

        return r;
    }
}
