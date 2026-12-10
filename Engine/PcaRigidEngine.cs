using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// PCA (1984) / StreetPave Rigid Pavement Thickness Design + Westergaard Stress &amp; Deflection Solutions.
/// Evaluates both Fatigue (flexural stress ratio) and Erosion (corner deflection power) criteria.
/// </summary>
public static class PcaRigidEngine
{
    public static double RadiusOfRelativeStiffness(double ec, double d, double mu, double k)
    {
        double denom = 12.0 * (1.0 - mu * mu) * Math.Max(k, 10.0);
        return Math.Pow(Math.Max(ec, 100000.0) * Math.Pow(Math.Max(d, 2.0), 3.0) / denom, 0.25);
    }

    /// <summary>Westergaard closed-form interior, edge, and corner stresses (psi) and interior deflection (mils).</summary>
    public static (double Interior, double Edge, double Corner, double DeflectionMils)
        Westergaard(double loadLbs, double tirePressurePsi, double d, double ec, double mu, double k)
    {
        double l = RadiusOfRelativeStiffness(ec, d, mu, k);
        double a = Math.Sqrt(Math.Max(loadLbs, 100.0) / (Math.PI * Math.Max(tirePressurePsi, 20.0)));
        double b = a < 1.724 * d ? Math.Sqrt(1.6 * a * a + d * d) - 0.675 * d : a;
        b = Math.Max(b, 0.5);

        // Interior stress (Westergaard 1926/1948)
        double sigmaInt = (3.0 * (1.0 + mu) * loadLbs) / (2.0 * Math.PI * d * d)
                          * (Math.Log(l / b) + 0.6159);

        // Edge stress (Westergaard 1948 circular load)
        double sigmaEdge = (3.0 * (1.0 + mu) * loadLbs) / (Math.PI * (3.0 + mu) * d * d)
                           * (Math.Log(ec * Math.Pow(d, 3) / (100.0 * k * Math.Pow(a, 4))) + 1.84 - 4.0 * mu / 3.0
                              + (1.0 - mu) / 2.0 + 1.18 * (1.0 + 2.0 * mu) * (a / l));

        // Corner stress (Pickett / Westergaard)
        double sigmaCorner = (3.0 * loadLbs) / (d * d)
                             * (1.0 - Math.Pow(a * Math.Sqrt(2.0) / l, 0.6));

        // Interior deflection (inches -> mils)
        double deflIn = (loadLbs / (8.0 * k * l * l))
                        * (1.0 + (1.0 / (2.0 * Math.PI)) * (Math.Log(a / (2.0 * l)) - 0.673) * Math.Pow(a / l, 2));
        double deflMils = Math.Max(deflIn * 1000.0, 0.1);

        return (Math.Max(sigmaInt, 0), Math.Max(sigmaEdge, 0), Math.Max(sigmaCorner, 0), deflMils);
    }

    /// <summary>PCA (1984) allowable fatigue repetitions Nf from stress ratio SR = sigma / Sc'.</summary>
    public static double PcaAllowableFatigue(double stressRatio)
    {
        if (stressRatio < 0.45) return double.PositiveInfinity; // unlimited fatigue life
        if (stressRatio > 0.55)
        {
            double logNf = 11.737 - 12.077 * stressRatio;
            return Math.Pow(10.0, Math.Max(logNf, 0));
        }
        // Transition range 0.45 <= SR <= 0.55
        double nf = Math.Pow(4.2577 / (stressRatio - 0.43248), 3.268);
        return nf;
    }

    /// <summary>PCA (1984) allowable erosion repetitions Ne using corner pressure p = k * w_c and PCA power P.</summary>
    private static double PcaAllowableErosion(double loadKips, bool isTandem, double d, double ec, double mu, double k, bool hasDowels, bool hasShoulder)
    {
        double l = RadiusOfRelativeStiffness(ec, d, mu, k);
        // Wheel load for corner deflection (half of single axle, or 0.65 of half tandem for dual-tandem corner superposition)
        double pLbs = isTandem ? (loadKips * 1000.0 * 0.325) : (loadKips * 1000.0 * 0.5);
        double a = Math.Sqrt(Math.Max(pLbs, 100.0) / (Math.PI * 100.0));
        // Westergaard corner deflection (inches)
        double wCorner = (pLbs / (k * l * l)) * Math.Max(1.1 - 0.88 * (a * Math.Sqrt(2.0) / l), 0.15);

        // Dowel & tied concrete shoulder deflection reduction factors (PCA 1984)
        if (hasDowels) wCorner *= 0.72;
        if (hasShoulder) wCorner *= 0.78;

        // Slab-subgrade interface pressure p (psi) = k * w_c
        double pressurePsi = k * wCorner;

        // PCA erosion power P = 268.7 * p^2 / (D * k^0.73)
        double power = 268.7 * pressurePsi * pressurePsi / (d * Math.Pow(Math.Max(k, 25.0), 0.73));
        // C1 adjustment factor (1.0 for normal untreated subbase, ~0.9 for stabilized)
        double c1 = 1.0;
        if (c1 * power <= 9.0) return double.PositiveInfinity; // below erosion threshold

        double logNe = 14.524 - 6.777 * Math.Pow(c1 * power - 9.0, 0.103);
        return Math.Pow(10.0, Math.Clamp(logNe, 1.0, 12.0));
    }

    public static PcaRigidResult Design(PcaRigidInputs inp)
    {
        var r = new PcaRigidResult();
        double ec = Math.Max(inp.ConcreteModulus, 1e6);
        double sc = Math.Max(inp.ModulusRupture, 200);
        double mu = Math.Clamp(inp.PoissonRatio, 0.05, 0.35);
        double k = Math.Clamp(inp.SubgradeK, 25, 1000);
        double lsf = Math.Clamp(inp.LoadSafetyFactor, 1.0, 1.5);

        int years = Math.Max(inp.DesignPeriodYears, 1);
        double g = inp.GrowthRate / 100.0;
        double gf = Math.Abs(g) > 1e-9 ? (Math.Pow(1 + g, years) - 1.0) / g : years;
        double totalSingle = Math.Max(inp.AnnualSingleAxles, 0) * gf;
        double totalTandem = Math.Max(inp.AnnualTandemAxles, 0) * gf;

        // Shoulder reduces critical edge stress by ~20% (PCA/StreetPave)
        double shoulderFactor = inp.HasConcreteShoulder ? 0.80 : 1.00;
        double singleLoadLbs = inp.SingleAxleLoadKips * 1000.0 * lsf * 0.5; // half axle (one wheelset)
        double tandemLoadLbs = inp.TandemAxleLoadKips * 1000.0 * lsf * 0.25; // one wheelset of tandem

        double chosenD = 16.0;
        double bestFatigue = 0, bestErosion = 0, srSingle = 0, srTandem = 0;
        (double Int, double Edge, double Corner, double Defl) wBest = (0, 0, 0, 0);
        bool found = false;

        for (double d = 4.0; d <= 16.0; d += 0.5)
        {
            var wSingle = Westergaard(singleLoadLbs, 100.0, d, ec, mu, k);
            var wTandem = Westergaard(tandemLoadLbs * 1.15, 100.0, d, ec, mu, k); // tandem interaction factor ~1.15

            double eqStressSingle = wSingle.Edge * shoulderFactor;
            double eqStressTandem = wTandem.Edge * shoulderFactor;

            double srs = eqStressSingle / sc;
            double srt = eqStressTandem / sc;

            double nfSingle = PcaAllowableFatigue(srs);
            double nfTandem = PcaAllowableFatigue(srt);

            double fatiguePct = ((double.IsInfinity(nfSingle) ? 0 : totalSingle / nfSingle)
                               + (double.IsInfinity(nfTandem) ? 0 : totalTandem / nfTandem)) * 100.0;

            double neSingle = PcaAllowableErosion(inp.SingleAxleLoadKips * lsf, false, d, ec, mu, k, inp.HasDowels, inp.HasConcreteShoulder);
            double neTandem = PcaAllowableErosion(inp.TandemAxleLoadKips * lsf, true, d, ec, mu, k, inp.HasDowels, inp.HasConcreteShoulder);

            double erosionPct = ((double.IsInfinity(neSingle) ? 0 : totalSingle / neSingle)
                               + (double.IsInfinity(neTandem) ? 0 : totalTandem / neTandem)) * 100.0;

            chosenD = d;
            bestFatigue = fatiguePct;
            bestErosion = erosionPct;
            srSingle = srs;
            srTandem = srt;
            wBest = wSingle;

            if (fatiguePct <= 100.0 && erosionPct <= 100.0)
            {
                found = true;
                break;
            }
        }

        r.SlabThickness = chosenD;
        r.RadiusOfRelativeStiffness = RadiusOfRelativeStiffness(ec, chosenD, mu, k);
        r.WestergaardInteriorStress = wBest.Int;
        r.WestergaardEdgeStress = wBest.Edge * shoulderFactor;
        r.WestergaardCornerStress = wBest.Corner;
        r.WestergaardDeflectionMils = wBest.Defl;
        r.StressRatioSingle = srSingle;
        r.StressRatioTandem = srTandem;
        r.FatigueDamagePercent = Math.Min(bestFatigue, 999.9);
        r.ErosionDamagePercent = Math.Min(bestErosion, 999.9);
        r.MeetsCriteria = found;

        if (!found)
            r.GoverningCriterion = "Exceeds 16 in";
        else if (chosenD <= 4.0 && bestFatigue < 1.0 && bestErosion < 1.0)
            r.GoverningCriterion = "Minimum Thickness";
        else
            r.GoverningCriterion = bestFatigue >= bestErosion ? "Fatigue" : "Erosion";

        r.Notes.Add($"Radius of relative stiffness ℓ = {r.RadiusOfRelativeStiffness:F2} in (Ec = {ec:N0} psi, k = {k:N0} pci).");
        r.Notes.Add($"Cumulative design-lane axles ({years} yrs): {totalSingle:N0} single ({inp.SingleAxleLoadKips:F0}k), {totalTandem:N0} tandem ({inp.TandemAxleLoadKips:F0}k), LSF = {lsf:F2}.");
        r.Notes.Add($"Westergaard stresses (single wheel, LSF applied): Interior = {r.WestergaardInteriorStress:F1} psi, Edge = {r.WestergaardEdgeStress:F1} psi, Corner = {r.WestergaardCornerStress:F1} psi.");
        r.Notes.Add($"Fatigue damage = {r.FatigueDamagePercent:F1}% (SR single = {srSingle:F3}, tandem = {srTandem:F3}). Erosion damage = {r.ErosionDamagePercent:F1}%.");
        r.Notes.Add($"Joints: {(inp.HasDowels ? "Doweled" : "Undoweled")} | Shoulder: {(inp.HasConcreteShoulder ? "Tied Concrete Shoulder" : "No Concrete Shoulder")} | Governing: {r.GoverningCriterion}.");
        return r;
    }
}
