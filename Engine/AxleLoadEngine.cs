using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// Mixed-Fleet Axle Load Equivalency Engine (NAUE AxleLoad methodology).
/// Supports AASHTO (80 kN / 18 kip), EU / RStO (100 kN / 10 t), and LCPC France (130 kN / 13 t)
/// reference axles with single/tandem/tridem configurations, single/dual wheel tire-width factors,
/// and rutting/channelization factors (Spurbildungseffekt).
/// </summary>
public static class AxleLoadEngine
{
    public static (string Name, double SingleRefKn, double TandemRefKn, double TridemRefKn)
        GetStandardReference(AxleLoadStandard std) => std switch
    {
        AxleLoadStandard.Eu100kN => ("EU / RStO (100 kN)", 100.0, 185.0, 265.0),
        AxleLoadStandard.Lcpc130kN => ("LCPC France (130 kN)", 130.0, 240.0, 345.0),
        _ => ("AASHTO / SHC 308 (80 kN)", 80.0, 148.0, 212.0)
    };

    public static double ComputeRowLef(AxleLoadItem item, AxleLoadStandard std, double exponent)
    {
        if (item.AxleLoadKn <= 0) return 0;
        var (_, sRef, tRef, triRef) = GetStandardReference(std);
        double refKn = item.AxleConfig switch
        {
            AxleConfiguration.Tandem => tRef,
            AxleConfiguration.Tridem => triRef,
            _ => sRef
        };

        // Wheel geometry & contact-width factor: single tires concentrate stress relative to dual tires
        double wheelFactor = item.WheelConfig == WheelType.Dual
            ? 1.00
            : 1.00 + 0.15 * Math.Clamp((30.0 - Math.Max(item.TireWidthCm, 10.0)) / 15.0, 0.0, 1.0);

        double n = Math.Clamp(exponent, 2.0, 12.0);
        return wheelFactor * Math.Pow(item.AxleLoadKn / refKn, n);
    }

    public static AxleLoadResult Compute(AxleLoadInputs inp, TrafficData? syncToTraffic = null)
    {
        var (name, refSingleKn, _, _) = GetStandardReference(inp.Standard);
        double n = Math.Clamp(inp.DamageExponent, 2.0, 12.0);
        double rutFactor = Math.Clamp(inp.RuttingLaneFactor, 0.5, 1.5);

        var r = new AxleLoadResult
        {
            ReferenceStandardName = name,
            ReferenceAxleKn = refSingleKn,
            DamageExponent = n
        };

        double totalRaw = 0;
        double totalEqSelected = 0;

        foreach (var item in inp.Items)
        {
            double lef = ComputeRowLef(item, inp.Standard, n);
            double eq = Math.Max(item.Passes, 0) * lef * rutFactor;
            item.LEF = Math.Round(lef, 4);
            item.EquivalentPasses = Math.Round(eq, 0);

            totalRaw += Math.Max(item.Passes, 0);
            totalEqSelected += eq;

            r.ItemsSnapshot.Add(new AxleLoadItem
            {
                Description = item.Description,
                AxleConfig = item.AxleConfig,
                WheelConfig = item.WheelConfig,
                AxleLoadKn = item.AxleLoadKn,
                TireWidthCm = item.TireWidthCm,
                Passes = item.Passes,
                LEF = item.LEF,
                EquivalentPasses = item.EquivalentPasses
            });
        }

        // Convert total equivalent passes across all 3 international reference axles
        double eq80kN = totalEqSelected * Math.Pow(refSingleKn / 80.0, n);
        double eq100kN = totalEqSelected * Math.Pow(refSingleKn / 100.0, n);
        double eq130kN = totalEqSelected * Math.Pow(refSingleKn / 130.0, n);

        r.TotalRawPasses = totalRaw;
        r.TotalEquivalentPasses = totalEqSelected;
        r.Equivalent80kN_ESAL_Millions = eq80kN / 1e6;
        r.Equivalent100kN_EU_Millions = eq100kN / 1e6;
        r.Equivalent130kN_LCPC_Millions = eq130kN / 1e6;
        r.WeightedAverageLEF = totalRaw > 0 ? totalEqSelected / totalRaw : 0;

        r.Notes.Add($"Reference guideline: {name} | Damage exponent n = {n:F1} | Channelization/rutting factor = {rutFactor:F2}.");
        r.Notes.Add($"Total raw axle passes = {totalRaw:N0} → Equivalent passes ({refSingleKn:F0} kN) = {totalEqSelected:N0} (Weighted LEF = {r.WeightedAverageLEF:F3}).");
        r.Notes.Add($"Cross-standard equivalents: AASHTO 80 kN = {r.Equivalent80kN_ESAL_Millions:F3} M ESAL | EU 100 kN = {r.Equivalent100kN_EU_Millions:F3} M | LCPC 130 kN = {r.Equivalent130kN_LCPC_Millions:F3} M.");

        if (syncToTraffic != null && eq80kN > 0)
        {
            // Sync shared TrafficData so DesignESAL matches exact mixed-fleet 80 kN ESAL
            syncToTraffic.DesignPeriodYears = 20;
            syncToTraffic.GrowthRate = 0.0;
            syncToTraffic.DirectionalDistribution = 100.0;
            syncToTraffic.LaneDistribution = 100.0;
            syncToTraffic.TruckFactor = 1.0;
            syncToTraffic.AnnualTruckVolume = eq80kN / 20.0;
            syncToTraffic.ComputeESAL();
            r.Notes.Add($"Synced AASHTO 80 kN Design ESAL (W18 = {syncToTraffic.DesignESAL:F3} M) to shared project traffic.");
        }

        return r;
    }
}
