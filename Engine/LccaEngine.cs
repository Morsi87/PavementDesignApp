using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// Life-Cycle Cost Analysis (LCCA) following FHWA RealCost deterministic NPV / EUAC methodology.
/// Compares Flexible (AASHTO 93) vs. Rigid (AASHTO 93) pavement alternatives over the analysis period.
/// </summary>
public static class LccaEngine
{
    public static LccaResult Evaluate(PavementProject project)
    {
        var inp = project.Lcca;
        var r = new LccaResult();

        // Ensure both Flexible and Rigid thicknesses are available
        var flex = project.FlexibleResult ?? Aashto93.DesignFlexible(project.Flexible, project.Traffic);
        var rigid = project.RigidResult ?? Aashto93.DesignRigid(project.Rigid, project.Traffic);

        int n = Math.Max(inp.AnalysisPeriodYears, 5);
        double i = Math.Max(inp.DiscountRatePercent, 0.1) / 100.0;
        double laneMiles = Math.Max(inp.LaneMiles, 0.1);
        double laneWidthFt = Math.Max(inp.LaneWidthFt, 8.0);

        double areaSqYd = laneMiles * 5280.0 * laneWidthFt / 9.0;
        r.TotalAreaSqYd = areaSqYd;
        r.FlexibleACIn = flex.ACThickness;
        r.FlexibleBaseIn = flex.BaseThickness;
        r.FlexibleSubbaseIn = flex.SubbaseThickness;
        r.RigidSlabIn = rigid.SlabThickness;

        // Present worth of uniform series factor (P/A, i, n) and capital recovery factor (A/P, i, n)
        double pwSeries = (1.0 - Math.Pow(1.0 + i, -n)) / i;
        double crf = 1.0 / pwSeries;

        // --- Flexible Alternative ---
        double flexUnitSqYd = flex.ACThickness * inp.AcCostPerSqYdIn
                            + flex.BaseThickness * inp.BaseCostPerSqYdIn
                            + flex.SubbaseThickness * inp.SubbaseCostPerSqYdIn;
        r.FlexibleInitialCost = areaSqYd * flexUnitSqYd;

        double flexRehabCost = areaSqYd * inp.FlexibleRehabCostPerSqYd;
        double flexRehabPV = 0;
        int flexLastRehabYr = 0;
        int flexCycle = Math.Max(inp.FlexibleRehabYear, 5);
        for (int yr = flexCycle; yr < n; yr += flexCycle)
        {
            flexRehabPV += flexRehabCost / Math.Pow(1.0 + i, yr);
            flexLastRehabYr = yr;
        }
        r.FlexibleRehabPV = flexRehabPV;
        r.FlexibleMaintPV = inp.FlexibleAnnualMaintPerLaneMile * laneMiles * pwSeries;

        // Prorated salvage value of last rehab at year n (FHWA RealCost straight-line remaining life)
        if (flexLastRehabYr > 0)
        {
            double remainingFrac = Math.Max(0, (double)(flexCycle - (n - flexLastRehabYr)) / flexCycle);
            r.FlexibleSalvagePV = (flexRehabCost * remainingFrac) / Math.Pow(1.0 + i, n);
        }
        r.FlexibleNPV = r.FlexibleInitialCost + r.FlexibleRehabPV + r.FlexibleMaintPV - r.FlexibleSalvagePV;
        r.FlexibleEUAC = r.FlexibleNPV * crf;

        // --- Rigid Alternative ---
        double rigidUnitSqYd = rigid.SlabThickness * inp.PccCostPerSqYdIn + inp.RigidSubbaseCostPerSqYd;
        r.RigidInitialCost = areaSqYd * rigidUnitSqYd;

        double rigidRehabCost = areaSqYd * inp.RigidRehabCostPerSqYd;
        double rigidRehabPV = 0;
        int rigidLastRehabYr = 0;
        int rigidCycle = Math.Max(inp.RigidRehabYear, 5);
        for (int yr = rigidCycle; yr < n; yr += rigidCycle)
        {
            rigidRehabPV += rigidRehabCost / Math.Pow(1.0 + i, yr);
            rigidLastRehabYr = yr;
        }
        r.RigidRehabPV = rigidRehabPV;
        r.RigidMaintPV = inp.RigidAnnualMaintPerLaneMile * laneMiles * pwSeries;

        if (rigidLastRehabYr > 0)
        {
            double remainingFrac = Math.Max(0, (double)(rigidCycle - (n - rigidLastRehabYr)) / rigidCycle);
            r.RigidSalvagePV = (rigidRehabCost * remainingFrac) / Math.Pow(1.0 + i, n);
        }
        r.RigidNPV = r.RigidInitialCost + r.RigidRehabPV + r.RigidMaintPV - r.RigidSalvagePV;
        r.RigidEUAC = r.RigidNPV * crf;

        r.NpvSavings = Math.Abs(r.FlexibleNPV - r.RigidNPV);
        r.RecommendedAlternative = r.FlexibleNPV <= r.RigidNPV ? "Flexible Pavement" : "Rigid Pavement";

        r.Notes.Add($"Project area: {laneMiles:F2} lane-mi × {laneWidthFt:F1} ft = {areaSqYd:N0} sq.yd | Analysis period = {n} yrs | Discount rate = {inp.DiscountRatePercent:F1}%.");
        r.Notes.Add($"Flexible section ({flex.ACThickness:F1}\" AC / {flex.BaseThickness:F1}\" Base / {flex.SubbaseThickness:F1}\" Subbase): Initial ${r.FlexibleInitialCost:N0}, Rehab PV ${r.FlexibleRehabPV:N0}, Maint PV ${r.FlexibleMaintPV:N0}, Salvage -${r.FlexibleSalvagePV:N0} → NPV ${r.FlexibleNPV:N0} (EUAC ${r.FlexibleEUAC:N0}/yr).");
        r.Notes.Add($"Rigid section ({rigid.SlabThickness:F1}\" PCC Slab): Initial ${r.RigidInitialCost:N0}, Rehab PV ${r.RigidRehabPV:N0}, Maint PV ${r.RigidMaintPV:N0}, Salvage -${r.RigidSalvagePV:N0} → NPV ${r.RigidNPV:N0} (EUAC ${r.RigidEUAC:N0}/yr).");
        r.Notes.Add($"Lowest life-cycle cost: {r.RecommendedAlternative} (saves ${r.NpvSavings:N0} in NPV).");
        return r;
    }
}
