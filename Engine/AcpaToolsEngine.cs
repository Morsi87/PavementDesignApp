using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// ACPA App Library Engineering Utilities:
/// 1. Concrete Evaporation Rate (ACI 305R-10 / Menzel / Uno formula for hot-weather concreting)
/// 2. Subgrade &amp; Composite k-Value Calculator (ACPA / AASHTO 1993)
/// 3. ACPA Quick ESAL Calculator (Flexible vs. Rigid ESALs by roadway class)
/// </summary>
public static class AcpaToolsEngine
{
    public static readonly string[] SubbasePresets =
    {
        "None / Unbound Subgrade Only (0 mm)",
        "Granular Base (E = 30,000 psi)",
        "Asphalt-Treated Base — ATB (E = 350,000 psi)",
        "Cement-Treated Base — CTB (E = 700,000 psi)",
        "Lean Concrete Base — LCB (E = 1,500,000 psi)"
    };

    public static readonly string[] RoadClasses =
    {
        "Residential / Local (Flex TF=0.35 / Rigid TF=0.50)",
        "Collector (Flex TF=0.60 / Rigid TF=0.90)",
        "Minor Arterial (Flex TF=0.85 / Rigid TF=1.25)",
        "Major Arterial (Flex TF=1.15 / Rigid TF=1.70)",
        "Urban Interstate (Flex TF=1.35 / Rigid TF=2.05)",
        "Rural Interstate (Flex TF=1.65 / Rigid TF=2.50)"
    };

    public static void ApplySubbasePreset(AcpaToolsInputs inp, string preset)
    {
        inp.SubbasePreset = preset;
        if (preset.StartsWith("None")) { inp.SubbaseThicknessMm = 0; inp.SubbaseModulusPsi = 0; }
        else if (preset.Contains("Granular")) { inp.SubbaseThicknessMm = 150; inp.SubbaseModulusPsi = 30000; }
        else if (preset.Contains("ATB")) { inp.SubbaseThicknessMm = 150; inp.SubbaseModulusPsi = 350000; }
        else if (preset.Contains("CTB")) { inp.SubbaseThicknessMm = 150; inp.SubbaseModulusPsi = 700000; }
        else if (preset.Contains("LCB")) { inp.SubbaseThicknessMm = 150; inp.SubbaseModulusPsi = 1500000; }
    }

    public static (double FlexTf, double RigidTf) GetRoadClassTruckFactors(string roadClass)
    {
        if (roadClass.StartsWith("Residential")) return (0.35, 0.50);
        if (roadClass.StartsWith("Collector")) return (0.60, 0.90);
        if (roadClass.StartsWith("Minor")) return (0.85, 1.25);
        if (roadClass.StartsWith("Major")) return (1.15, 1.70);
        if (roadClass.StartsWith("Urban")) return (1.35, 2.05);
        return (1.65, 2.50);
    }

    public static AcpaToolsResult Evaluate(AcpaToolsInputs inp, TrafficData? syncTraffic = null)
    {
        var r = new AcpaToolsResult();

        // ===== 1. Concrete Evaporation Rate (Uno / ACI 305R-10) =====
        // E (kg/m²/hr) = 5 * ((Tc + 18)^2.5 - r * (Ta + 18)^2.5) * (V + 4) * 1e-6
        double tc = Math.Clamp(inp.ConcreteTempC, 0.0, 60.0);
        double ta = Math.Clamp(inp.AirTempC, -10.0, 60.0);
        double rh = Math.Clamp(inp.RelativeHumidityPct, 1.0, 100.0) / 100.0;
        double vKmh = Math.Max(inp.WindSpeedKmh, 0.0);

        double evapKg = 5.0 * (Math.Pow(tc + 18.0, 2.5) - rh * Math.Pow(ta + 18.0, 2.5)) * (vKmh + 4.0) * 1e-6;
        evapKg = Math.Max(evapKg, 0.0);
        double evapLb = evapKg * 0.204816;

        r.EvaporationRateKgM2Hr = evapKg;
        r.EvaporationRateLbFt2Hr = evapLb;

        if (evapKg < 0.50)
        {
            r.EvaporationRiskLevel = "LOW RISK";
            r.EvaporationRecommendation = "Standard curing procedures are adequate (ACI 305R).";
        }
        else if (evapKg <= 1.00)
        {
            r.EvaporationRiskLevel = "MODERATE RISK";
            r.EvaporationRecommendation = "Apply curing compound immediately after finishing; consider fogging or evaporation retarder.";
        }
        else
        {
            r.EvaporationRiskLevel = "HIGH RISK — CRACKING LIKELY";
            r.EvaporationRecommendation = "Mandatory ACI 305R hot-weather precautions: chill mix water/ice, night placement, windbreaks, fog misting, and evaporation retarder.";
        }

        // ===== 2. Subgrade & Composite k-Value (ACPA / AASHTO 1993) =====
        double cbr = Math.Clamp(inp.SubgradeCbr, 1.0, 40.0);
        double mrPsi = cbr <= 10.0 ? 1500.0 * cbr : 2555.0 * Math.Pow(cbr, 0.64);
        double kSgPci = Math.Clamp(mrPsi / 19.4, 50.0, 400.0); // AASHTO 1993 k = Mr / 19.4

        double hSbIn = Math.Max(inp.SubbaseThicknessMm, 0.0) / 25.4;
        double eSbPsi = Math.Max(inp.SubbaseModulusPsi, 0.0);
        double kCompPci = kSgPci;

        if (hSbIn > 0.1 && eSbPsi > mrPsi)
        {
            // AASHTO 1993 Fig. 3.3 / ACPA analytical approximation for composite k over subbase
            double stiffnessRatio = Math.Pow(eSbPsi / Math.Max(mrPsi, 1500.0), 0.35);
            double thicknessBoost = 1.0 + 0.065 * hSbIn * (stiffnessRatio - 1.0);
            kCompPci = Math.Clamp(kSgPci * thicknessBoost, kSgPci, 800.0);
        }

        r.SubgradeMrPsi = mrPsi;
        r.SubgradeKPci = kSgPci;
        r.CompositeKPci = kCompPci;
        r.CompositeKMpaPerM = kCompPci * 0.271447; // 1 pci = 0.271447 MPa/m

        // ===== 3. ACPA Quick ESAL Calculator (Flexible vs. Rigid) =====
        var (flexTf, rigidTf) = GetRoadClassTruckFactors(inp.RoadClass);
        double adttTotal = Math.Max(inp.AADT, 0) * Math.Clamp(inp.PercentTrucks, 0, 100) / 100.0;
        double dd = Math.Clamp(inp.DirectionalPct, 1, 100) / 100.0;
        double dl = Math.Clamp(inp.LanePct, 1, 100) / 100.0;
        double adttLane = adttTotal * dd * dl;

        int yrs = Math.Max(inp.DesignLifeYears, 1);
        double g = inp.GrowthRatePct / 100.0;
        double gf = Math.Abs(g) > 1e-9 ? (Math.Pow(1.0 + g, yrs) - 1.0) / g : yrs;

        double totalTrucksLane = adttLane * 365.0 * gf;
        r.AdttDesignLane = adttLane;
        r.FlexibleEsalMillions = (totalTrucksLane * flexTf) / 1e6;
        r.RigidEsalMillions = (totalTrucksLane * rigidTf) / 1e6;

        if (syncTraffic != null && adttTotal > 0)
        {
            syncTraffic.AnnualTruckVolume = adttTotal * 365.0;
            syncTraffic.DirectionalDistribution = inp.DirectionalPct;
            syncTraffic.LaneDistribution = inp.LanePct;
            syncTraffic.DesignPeriodYears = yrs;
            syncTraffic.GrowthRate = inp.GrowthRatePct;
            syncTraffic.TruckFactor = flexTf;
            syncTraffic.ComputeESAL();
        }

        r.Notes.Add($"[Evaporation ACI 305R] Ta={ta:F0}°C, Tc={tc:F0}°C, RH={inp.RelativeHumidityPct:F0}%, Wind={vKmh:F0} km/h → E = {evapKg:F2} kg/m²/hr ({evapLb:F3} lb/ft²/hr) — {r.EvaporationRiskLevel}.");
        r.Notes.Add($"[Composite k-Value] CBR={cbr:F1}% → Mr={mrPsi:N0} psi, k_sg={kSgPci:N0} pci + {inp.SubbaseThicknessMm:F0} mm subbase (E={eSbPsi:N0} psi) → Composite k = {kCompPci:N0} pci ({r.CompositeKMpaPerM:F1} MPa/m).");
        r.Notes.Add($"[Quick ESAL] AADT={inp.AADT:N0}, {inp.PercentTrucks:F1}% trucks, {yrs} yrs @ {inp.GrowthRatePct:F1}% (GF={gf:F2}) → Flexible ESAL = {r.FlexibleEsalMillions:F2} M | Rigid ESAL = {r.RigidEsalMillions:F2} M.");
        return r;
    }
}
