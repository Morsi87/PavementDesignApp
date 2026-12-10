using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// MEPDG Lite — Simplified Mechanistic-Empirical Flexible Pavement Analysis.
/// Uses Odemark's Method of Equivalent Thicknesses (MET) + Boussinesq layered elastic reduction
/// to estimate critical tensile strain at the bottom of AC (εt) and compressive strain on subgrade (εc),
/// coupled with Asphalt Institute MS-1 / MEPDG fatigue and rutting transfer functions.
/// </summary>
public static class MepdgLiteEngine
{
    public static MepdgLiteResult Analyze(MepdgLiteInputs inp, TrafficData traffic)
    {
        var r = new MepdgLiteResult();
        traffic.ComputeESAL();
        double w18Millions = Math.Max(traffic.DesignESAL, 1e-4);
        double w18Raw = w18Millions * 1e6;

        double h1 = Math.Max(inp.ACThickness, 1.0);
        double h2 = Math.Max(inp.BaseThickness, 0.0);
        double h3 = Math.Max(inp.SubbaseThickness, 0.0);

        double e1 = Math.Max(inp.ACModulus, 50000);
        double e2 = Math.Max(inp.BaseModulus, 5000);
        double e3 = Math.Max(inp.SubbaseModulus, 3000);
        double mr = Math.Max(inp.SubgradeModulus, 1500);

        double p = Math.Max(inp.TirePressurePsi, 20.0);
        double load = Math.Max(inp.WheelLoadLbs, 1000.0);
        double a = Math.Sqrt(load / (Math.PI * p)); // circular contact radius (in)
        const double mu = 0.35;

        // Odemark equivalent thickness of AC over underlying support (E_eq_below)
        double eSupport = h2 > 0
            ? (e2 * h2 + e3 * h3 + mr * 12.0) / (h2 + h3 + 12.0)
            : mr;
        double he1 = 0.9 * h1 * Math.Pow(e1 / Math.Max(eSupport, 1500), 1.0 / 3.0);

        // Equivalent thickness of all layers above subgrade
        double heTotal = 0.9 * h1 * Math.Pow(e1 / mr, 1.0 / 3.0)
                       + 0.8 * h2 * Math.Pow(e2 / mr, 1.0 / 3.0)
                       + 0.8 * h3 * Math.Pow(e3 / mr, 1.0 / 3.0);

        // Critical radial tensile strain at bottom of AC (Boussinesq + Burmister stiffness ratio correction)
        double z1 = Math.Max(he1, 1.0);
        double rRatio1 = a / z1;
        double sigmaZ1 = p * (1.0 - Math.Pow(1.0 / (1.0 + rRatio1 * rRatio1), 1.5));
        double bendingFactor = Math.Pow(e1 / Math.Max(eSupport, 1500), 0.28);
        double radialStressAC = sigmaZ1 * bendingFactor * (1.0 + mu) * 0.55;
        double epsT = Math.Max(radialStressAC / e1, 1e-6); // strain (in/in)

        // Critical vertical compressive strain on top of subgrade
        double zSub = Math.Max(heTotal, 2.0);
        double rRatioSub = a / zSub;
        double sigmaZSub = p * (1.0 - Math.Pow(1.0 / (1.0 + rRatioSub * rRatioSub), 1.5));
        double sigmaRSub = p * 0.5 * ((1.0 + 2.0 * mu)
                            - 2.0 * (1.0 + mu) / Math.Sqrt(1.0 + rRatioSub * rRatioSub)
                            + 1.0 / Math.Pow(1.0 + rRatioSub * rRatioSub, 1.5));
        double epsC = Math.Max((sigmaZSub - 2.0 * mu * sigmaRSub) / mr, 1e-6);

        // Surface deflection (mils) — Odemark-Boussinesq two-layer deflection
        double deflIn = (1.5 * p * a / mr) * (1.0 / Math.Sqrt(1.0 + Math.Pow(heTotal / a, 2.0)))
                      + (1.5 * p * a / e1) * (1.0 - 1.0 / Math.Sqrt(1.0 + Math.Pow(h1 / a, 2.0)));
        double deflMils = deflIn * 1000.0;

        // Asphalt Institute MS-1 / MEPDG fatigue transfer function
        double va = Math.Clamp(inp.ACAirVoids, 1.0, 20.0);
        double vbe = Math.Clamp(inp.ACEffectiveBinder, 2.0, 25.0);
        double m = 4.84 * (vbe / (va + vbe) - 0.69);
        double c = Math.Pow(10.0, m);
        double nfRaw = 0.0796 * c * Math.Pow(epsT, -3.291) * Math.Pow(e1, -0.854);

        // Asphalt Institute subgrade rutting transfer function
        double ndRaw = 1.365e-9 * Math.Pow(epsC, -4.477);

        double fatigueDamage = w18Raw / Math.Max(nfRaw, 1.0);
        double ruttingDamage = w18Raw / Math.Max(ndRaw, 1.0);

        // MEPDG bottom-up fatigue cracking (%) logistic transfer function
        double logD = Math.Log10(Math.Max(fatigueDamage, 1e-6));
        double fatigueCrackingPct = 100.0 / (1.0 + Math.Exp(6.0 - 2.4 * (logD + 0.5)));

        // Simplified total rutting estimate (in) scaled around 0.50 in failure threshold at D_rut = 1.0
        double totalRuttingIn = 0.50 * Math.Pow(Math.Max(ruttingDamage, 1e-6), 0.35);

        r.ACThickness = h1;
        r.BaseThickness = h2;
        r.SubbaseThickness = h3;
        r.TensileStrainMicro = epsT * 1e6;
        r.CompressiveStrainMicro = epsC * 1e6;
        r.SurfaceDeflectionMils = deflMils;
        r.DesignESAL = w18Millions;
        r.FatigueLifeESAL = nfRaw / 1e6;
        r.RuttingLifeESAL = ndRaw / 1e6;
        r.FatigueDamageRatio = fatigueDamage;
        r.RuttingDamageRatio = ruttingDamage;
        r.PredictedFatigueCrackingPct = Math.Clamp(fatigueCrackingPct, 0, 100);
        r.PredictedTotalRuttingIn = Math.Min(totalRuttingIn, 3.0);
        r.MeetsCriteria = fatigueDamage <= 1.0 && ruttingDamage <= 1.0;

        if (r.MeetsCriteria)
            r.GoverningMode = fatigueDamage >= ruttingDamage ? "Adequate (Fatigue closest)" : "Adequate (Rutting closest)";
        else if (fatigueDamage > 1.0 && ruttingDamage > 1.0)
            r.GoverningMode = "Fatigue & Rutting Exceeded";
        else
            r.GoverningMode = fatigueDamage > 1.0 ? "Fatigue Cracking" : "Subgrade Rutting";

        r.Notes.Add($"Odemark equivalent thickness above subgrade = {heTotal:F2} in (contact radius a = {a:F2} in at {p:N0} psi).");
        r.Notes.Add($"Critical strains: AC bottom tensile εt = {r.TensileStrainMicro:F1} με | Subgrade compressive εc = {r.CompressiveStrainMicro:F1} με | Surface deflection = {r.SurfaceDeflectionMils:F1} mils.");
        r.Notes.Add($"Allowable repetitions: Fatigue Nf = {r.FatigueLifeESAL:F2} M ESAL (D = {fatigueDamage:F2}) | Rutting Nd = {r.RuttingLifeESAL:F2} M ESAL (D = {ruttingDamage:F2}).");
        r.Notes.Add($"Predicted distresses at W18 = {w18Millions:F3} M: Fatigue cracking ≈ {r.PredictedFatigueCrackingPct:F1}% | Total rutting ≈ {r.PredictedTotalRuttingIn:F2} in.");
        r.Notes.Add("Note: MEPDG Lite uses Odemark-Boussinesq + Asphalt Institute MS-1 transfer functions (uncalibrated to a specific state DOT climate).");
        return r;
    }
}
