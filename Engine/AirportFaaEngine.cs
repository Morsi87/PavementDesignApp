using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// Airport Pavement Design Engine per FAA Advisory Circular AC 150/5320-6G.
/// Supports Flexible (P-401 / P-403 / P-209 / P-154) and Rigid (P-501 / P-306 / P-209)
/// runway, taxiway, and apron structural design using Cumulative Damage Factor (CDF ≤ 1.0).
/// </summary>
public static class AirportFaaEngine
{
    public static readonly string[] AircraftPresets =
    {
        "General Aviation / Business Jet (45 t, Dual Wheel D)",
        "B737-800 / A320 (Code C — 79 t, Dual Wheel D)",
        "A330-300 / B787-9 (Code E — 242 t, Dual-Tandem 2D)",
        "B777-300ER (Code E — 352 t, Triple-Dual 3D)",
        "B747-400 (Code F — 397 t, Dual-Tandem 2D)"
    };

    public static void ApplyAircraftPreset(AirportFaaInputs inp, string preset)
    {
        inp.AircraftPreset = preset;
        if (preset.Contains("General Aviation")) { inp.GrossWeightTons = 45; inp.WheelsPerMainGear = 2; inp.TirePressurePsi = 180; inp.AnnualDepartures = 2500; }
        else if (preset.Contains("B737")) { inp.GrossWeightTons = 79; inp.WheelsPerMainGear = 2; inp.TirePressurePsi = 205; inp.AnnualDepartures = 6000; }
        else if (preset.Contains("A330")) { inp.GrossWeightTons = 242; inp.WheelsPerMainGear = 4; inp.TirePressurePsi = 215; inp.AnnualDepartures = 4000; }
        else if (preset.Contains("B777")) { inp.GrossWeightTons = 352; inp.WheelsPerMainGear = 6; inp.TirePressurePsi = 221; inp.AnnualDepartures = 3000; }
        else { inp.GrossWeightTons = 397; inp.WheelsPerMainGear = 4; inp.TirePressurePsi = 200; inp.AnnualDepartures = 2000; }
    }

    public static AirportFaaResult Design(AirportFaaInputs inp)
    {
        var r = new AirportFaaResult
        {
            PavementType = inp.PavementType,
            AircraftName = inp.AircraftPreset
        };

        double grossLbs = Math.Max(inp.GrossWeightTons, 5.0) * 2204.62;
        bool isHeavyCommercial = grossLbs >= 100000.0; // FAA AC 150/5320-6G stabilized base threshold
        int wheelsPerGear = Math.Clamp(inp.WheelsPerMainGear, 1, 6);
        int mainGears = grossLbs > 800000 ? 4 : 2; // B747 has 4 main gear bogies; most others have 2

        // 95% of aircraft gross weight carried on main landing gears per FAA AC 150/5320-6G
        double mainGearLoadLbs = (0.95 * grossLbs) / mainGears;
        double wheelLoadLbs = mainGearLoadLbs / wheelsPerGear;
        double tirePsi = Math.Clamp(inp.TirePressurePsi, 80.0, 260.0);

        double cbr = Math.Clamp(inp.SubgradeCbr, 2.0, 30.0);
        double eSgPsi = 1500.0 * cbr; // FAA AC 150/5320-6G Eq. E_sg = 1500 * CBR

        r.GrossWeightLbs = grossLbs;
        r.SingleWheelLoadLbs = wheelLoadLbs;
        r.SubgradeModulusPsi = eSgPsi;

        // Pass-to-coverage ratio (typical P/C ≈ 3.2 for dual, 1.8 for dual-tandem, 1.5 for triple-dual)
        double pToC = wheelsPerGear == 1 ? 5.2 : wheelsPerGear == 2 ? 3.2 : wheelsPerGear == 4 ? 1.8 : 1.5;
        double totalCoverages = (Math.Max(inp.AnnualDepartures, 100) * Math.Max(inp.DesignLifeYears, 5)) / pToC;

        // Equivalent Single Wheel Load (ESWL) interaction multiplier for multi-wheel bogies
        double gearInteraction = wheelsPerGear == 1 ? 1.0 : wheelsPerGear == 2 ? 1.38 : wheelsPerGear == 4 ? 1.85 : 2.15;
        double eswlLbs = wheelLoadLbs * gearInteraction;

        if (inp.PavementType == AirportPavementType.Flexible_P401)
        {
            // FAA AC 150/5320-6G minimum layer thicknesses
            double p401In = isHeavyCommercial ? 5.0 : 4.0;          // P-401 HMA (125 mm or 100 mm)
            double p403In = isHeavyCommercial ? 5.0 : 0.0;          // P-403 Stabilized Base (125 mm for >=100k lbs)
            double p209In = isHeavyCommercial ? 8.0 : 6.0;          // P-209 Crushed Aggregate Base

            // Iterate P-154 subbase thickness (in) using Odemark-Boussinesq subgrade strain & FAA subgrade failure CDF <= 1.0
            double p154In = 6.0;
            double cdf = 1.0;
            for (double subIn = 6.0; subIn <= 48.0; subIn += 1.0)
            {
                double he = 0.9 * p401In * Math.Pow(200000.0 / eSgPsi, 1.0 / 3.0)
                          + 0.85 * p403In * Math.Pow(400000.0 / eSgPsi, 1.0 / 3.0)
                          + 0.80 * p209In * Math.Pow(50000.0 / eSgPsi, 1.0 / 3.0)
                          + 0.75 * subIn * Math.Pow(20000.0 / eSgPsi, 1.0 / 3.0);

                double a = Math.Sqrt(eswlLbs / (Math.PI * tirePsi));
                double rRatio = a / Math.Max(he, 6.0);
                double sigmaZ = tirePsi * (1.0 - Math.Pow(1.0 / (1.0 + rRatio * rRatio), 1.5));
                double epsV = Math.Max(sigmaZ / eSgPsi, 1e-5);

                // FAA AC 150/5320-6G subgrade failure model (calibrated log10(C) vs vertical strain εv)
                double cAllow = Math.Pow(10.0, Math.Clamp(1.0 / Math.Pow(epsV * 1000.0, 0.35) * 4.2, 2.0, 9.0));
                // Standard Asphalt Institute / FAA subgrade vertical strain transfer check
                double cAllowStd = 1.365e-9 * Math.Pow(epsV, -4.477) * 0.25;
                double allowCov = Math.Min(cAllow, cAllowStd);

                cdf = totalCoverages / Math.Max(allowCov, 1.0);
                p154In = subIn;
                if (cdf <= 1.0) break;
            }

            r.SurfaceP401Mm = Math.Ceiling((p401In * 25.4) / 10.0) * 10.0;
            r.StabilizedBaseP403Mm = Math.Ceiling((p403In * 25.4) / 10.0) * 10.0;
            r.CrushedBaseP209Mm = Math.Ceiling((p209In * 25.4) / 10.0) * 10.0;
            r.SubbaseP154Mm = Math.Ceiling((p154In * 25.4) / 10.0) * 10.0;
            r.TotalFlexibleThicknessMm = r.SurfaceP401Mm + r.StabilizedBaseP403Mm + r.CrushedBaseP209Mm + r.SubbaseP154Mm;
            r.CumulativeDamageFactorCDF = Math.Min(cdf, 9.99);
            r.MeetsCriteria = cdf <= 1.0;

            r.Notes.Add($"FAA AC 150/5320-6G Flexible Design | Aircraft: {inp.AircraftPreset} ({grossLbs:N0} lbs, wheel = {wheelLoadLbs:N0} lbs, ESWL = {eswlLbs:N0} lbs).");
            r.Notes.Add($"Subgrade CBR = {cbr:F1}% → E_sg = {eSgPsi:N0} psi | 20-yr coverages = {totalCoverages:N0} (P/C = {pToC:F1}) → CDF = {r.CumulativeDamageFactorCDF:F2} ({(r.MeetsCriteria ? "PASS ≤ 1.0" : "CHECK")}).");
            r.Notes.Add($"Recommended FAA Section: P-401 HMA {r.SurfaceP401Mm:F0} mm" + (r.StabilizedBaseP403Mm > 0 ? $" + P-403 Stabilized Base {r.StabilizedBaseP403Mm:F0} mm" : "") + $" + P-209 Crushed Base {r.CrushedBaseP209Mm:F0} mm + P-154 Subbase {r.SubbaseP154Mm:F0} mm (Total = {r.TotalFlexibleThicknessMm:F0} mm).");
        }
        else
        {
            // FAA AC 150/5320-6G Rigid Pavement (P-501 PCC over P-306 Stabilized Subbase + P-209)
            double p306Mm = isHeavyCommercial ? 150.0 : 0.0;
            double p209Mm = 150.0;
            double kComp = PavementDesignerEngine.ComputeCompositeK(cbr, isHeavyCommercial ? "CTB" : "Granular");
            double rFlex = Math.Max(inp.ConcreteFlexuralPsi, 500.0);
            double ec = Math.Max(inp.ConcreteModulusPsi, 3500000.0);

            double chosenD = 22.0;
            double cdf = 1.0;
            for (double d = isHeavyCommercial ? 10.0 : 6.0; d <= 24.0; d += 0.5)
            {
                var w = PcaRigidEngine.Westergaard(eswlLbs, tirePsi, d, ec, 0.15, kComp);
                // FAA AC 150/5320-6G assumes 25% load transfer across doweled joints (0.75 * free edge stress)
                double edgeStress = 0.75 * w.Edge;
                double df = rFlex / Math.Max(edgeStress, 1.0); // Design Factor R / sigma
                // FAA Rollings (1988) / AC 150/5320-6G SCI=80 rigid fatigue equation
                double logC = Math.Clamp((df - 0.589) / 0.145, 0.5, 9.0);
                double allowCov = Math.Pow(10.0, logC);
                cdf = totalCoverages / Math.Max(allowCov, 1.0);
                chosenD = d;
                if (cdf <= 1.0) break;
            }

            r.SlabP501In = chosenD;
            r.SlabP501Mm = Math.Ceiling((chosenD * 25.4) / 10.0) * 10.0;
            r.StabilizedSubbaseP306Mm = p306Mm;
            r.RigidSubbaseP209Mm = p209Mm;
            r.CumulativeDamageFactorCDF = Math.Min(cdf, 9.99);
            r.MeetsCriteria = cdf <= 1.0;
            // FAA AC 150/5320-6G Table 3-11 max joint spacing: <= 12.5 ft (D<9"), <= 15 ft (9-12"), <= 20 ft (D>12")
            r.MaxJointSpacingM = chosenD < 9.0 ? 3.8 : chosenD <= 12.0 ? 4.5 : 6.0;
            r.DowelSpec = chosenD < 12.0 ? "Ø25 mm × 450 mm @ 300 mm c/c" : chosenD < 16.0 ? "Ø32 mm × 500 mm @ 380 mm c/c" : "Ø38 mm × 500 mm @ 380 mm c/c";

            r.Notes.Add($"FAA AC 150/5320-6G Rigid Design | Aircraft: {inp.AircraftPreset} ({grossLbs:N0} lbs, ESWL = {eswlLbs:N0} lbs).");
            r.Notes.Add($"Composite k = {kComp:N0} pci | P-501 Slab D = {r.SlabP501Mm:F0} mm ({chosenD:F1} in) | 20-yr CDF = {r.CumulativeDamageFactorCDF:F2} ({(r.MeetsCriteria ? "PASS ≤ 1.0" : "CHECK")}).");
            r.Notes.Add($"Subbase: {(p306Mm > 0 ? $"P-306 Econocrete {p306Mm:F0} mm + " : "")}P-209 Crushed Aggregate {p209Mm:F0} mm | Max Joint Spacing = {r.MaxJointSpacingM:F1} m | Dowels: {r.DowelSpec}.");
        }

        return r;
    }
}
