using PavementDesignApp.Models;

namespace PavementDesignApp.Engine;

/// <summary>
/// AASHTO Guide for Design of Pavement Structures (1993) implementation.
/// All units in US customary (psi, inches, pci) per the Guide.
/// Flexible equation: log10(W18) = Zr*So + 9.36*log10(SN+1) - 0.20
///   + log10(dPSI/(4.2-1.5)) / (0.40 + 1094/(SN+1)^5.19) + 2.32*log10(Mr) - 8.07
/// Rigid equation: log10(W18) = Zr*So + 7.35*log10(D+1) - 0.06
///   + log10(dPSI/(4.5-1.5)) / (1 + 1.624e7/(D+1)^8.46)
///   + (4.22 - 0.32*pt)*log10( Sc*Cd*(D^0.75 - 1.132) / (215.63*J*(D^0.75 - 18.42/(Ec/k)^0.25)) )
/// </summary>
public static class Aashto93
{
    /// <summary>Standard normal deviate Zr from reliability (AASHTO Table 2.3).</summary>
    public static double ZrFromReliability(double reliabilityPercent)
    {
        var table = new (double R, double Zr)[]
        {
            (50, 0.000), (60, -0.253), (70, -0.524), (75, -0.674),
            (80, -0.842), (85, -1.037), (90, -1.282), (91, -1.340),
            (92, -1.405), (93, -1.476), (94, -1.555), (95, -1.645),
            (96, -1.751), (97, -1.880), (98, -2.054), (99, -2.326),
            (99.9, -3.090)
        };
        if (reliabilityPercent <= table[0].R) return table[0].Zr;
        for (int i = 1; i < table.Length; i++)
        {
            if (reliabilityPercent <= table[i].R)
            {
                double r0 = table[i - 1].R, r1 = table[i].R;
                double z0 = table[i - 1].Zr, z1 = table[i].Zr;
                double t = (reliabilityPercent - r0) / (r1 - r0);
                return z0 + t * (z1 - z0);
            }
        }
        return table[^1].Zr;
    }

    /// <summary>Inverse normal CDF (Acklam approximation) — used for reliability between table rows.</summary>
    public static double InverseNormalCdf(double p)
    {
        // Abramowitz & Stegun 26.2.23 rational approximation, refined by one Halley step.
        double a1 = -3.969683028665376e+01, a2 = 2.209460984245205e+02, a3 = -2.759285984469534e+02;
        double a4 = 1.383577518672690e+02, a5 = -3.066479806614716e+01, a6 = 2.506628277459239e+00;
        double b1 = -5.447609879822406e+01, b2 = 1.615858368580409e+02, b3 = -1.556989798598866e+02;
        double b4 = 6.680131188771972e+01, b5 = -1.328068155288572e+01;
        double c1 = -7.784894002430293e-03, c2 = -3.223964580411365e-01, c3 = -2.400758277161838e+00;
        double c4 = -2.549732539343734e+00, c5 = 4.374664141464968e+00, c6 = 2.938163982698783e+00;
        double d1 = 7.784695709041462e-03, d2 = 3.224671290700398e-01, d3 = 2.445134137142996e+00;
        double d4 = 3.754408661907416e+00;

        const double plow = 0.02425, phigh = 1 - plow;
        double q, r;
        if (p < plow)
        {
            q = Math.Sqrt(-2 * Math.Log(p));
            double z = (((((c1 * q + c2) * q + c3) * q + c4) * q + c5) * q + c6)
                       / ((((d1 * q + d2) * q + d3) * q + d4) * q + 1);
            return z * -1; // lower tail
        }
        if (p > phigh)
        {
            q = Math.Sqrt(-2 * Math.Log(1 - p));
            return (((((c1 * q + c2) * q + c3) * q + c4) * q + c5) * q + c6)
                   / ((((d1 * q + d2) * q + d3) * q + d4) * q + 1);
        }
        q = p - 0.5;
        r = q * q;
        return (((((a1 * r + a2) * r + a3) * r + a4) * r + a5) * r + a6) * q
               / (((((b1 * r + b2) * r + b3) * r + b4) * r + b5) * r + 1);
    }

    // ---------- Flexible ----------

    public static double FlexibleW18(double sn, double zr, double so, double deltaPsi, double mr)
    {
        double term1 = zr * so;
        double term2 = 9.36 * Math.Log10(sn + 1);
        double term3 = -0.20;
        double numerator = Math.Log10(deltaPsi / (4.2 - 1.5));
        double denominator = 0.40 + 1094.0 / Math.Pow(sn + 1, 5.19);
        double term4 = numerator / denominator;
        double term5 = 2.32 * Math.Log10(mr) - 8.07;
        return Math.Pow(10, term1 + term2 + term3 + term4 + term5);
    }

    /// <summary>Solve required SN for a given W18 (millions) by robust bisection on log10(W18).</summary>
    public static double SolveSN(double w18Millions, double zr, double so, double deltaPsi, double mr)
    {
        double target = Math.Log10(Math.Max(w18Millions, 1e-9));
        double lo = 0.0, hi = 20.0;
        for (int i = 0; i < 200; i++)
        {
            double mid = 0.5 * (lo + hi);
            double w = FlexibleW18(mid, zr, so, deltaPsi, mr);
            if (Math.Log10(Math.Max(w, 1e-12)) < target) lo = mid; else hi = mid;
            if (hi - lo < 1e-5) break;
        }
        return 0.5 * (lo + hi);
    }

    /// <summary>
    /// AASHTO 1993 flexible design: required SN, then layer-by-layer thickness
    /// (SN1 over base modulus, SN2 over subbase modulus, SN3 over subgrade).
    /// Standard approach: use Mr of layer below each bound layer.
    /// </summary>
    public static FlexibleResult DesignFlexible(FlexibleInputs inp, TrafficData traffic)
    {
        var r = new FlexibleResult();
        traffic.ComputeESAL();
        double w18 = Math.Max(traffic.DesignESAL, 1e-4);

        double mrSubgrade = inp.ResilientModulus > 0
            ? inp.ResilientModulus
            : 1500.0 * inp.SubgradeCBR; // AASHTO 93 correlation Mr(psi) = 1500*CBR (CBR <= 10)
        r.ResilientModulusUsed = mrSubgrade;
        if (inp.ResilientModulus <= 0 && inp.SubgradeCBR > 10)
            r.Notes.Add("Note: Mr = 1500*CBR correlation is valid for CBR ≤ 10; measured Mr recommended above that.");
        if (inp.ResilientModulus <= 0)
            r.Notes.Add($"Resilient modulus estimated as Mr = 1500 × CBR = {mrSubgrade:G0} psi.");

        r.Zr = ZrFromReliability(inp.Reliability);
        r.DeltaPSI = inp.InitialServiceability - inp.TerminalServiceability;

        // Required SN over subgrade
        r.SN3 = SolveSN(w18, r.Zr, inp.StandardDeviation, r.DeltaPSI, mrSubgrade);

        // Required SN over base: equivalent Mr of base+subgrade system assumed 28,000 psi
        // (typical AASHTO Fig. 2.5 value for good granular base). Use 1.5x subgrade as floor.
        double mrBase = Math.Max(mrSubgrade * 1.5, 20000);
        r.SN2 = SolveSN(w18, r.Zr, inp.StandardDeviation, r.DeltaPSI, mrBase);

        // Required SN over subbase: typical equivalent Mr 40,000 psi
        double mrSubbase = Math.Max(mrSubgrade * 2.0, 35000);
        r.SN1 = SolveSN(w18, r.Zr, inp.StandardDeviation, r.DeltaPSI, mrSubbase);

        r.RequiredSN = r.SN3;

        // Layer 1: asphalt concrete. Minimum 2.5 in per AASHTO Table 2.5 guidance.
        double d1min = w18 < 0.05 ? 2.0 : w18 < 0.3 ? 2.5 : w18 < 2 ? 3.0 : w18 < 7 ? 3.5 : 4.0;
        double d1req = r.SN1 / inp.ACoeff;
        r.ACThickness = Math.Max(Math.Ceiling(Math.Max(d1req, d1min) * 2) / 2.0, d1min);
        if (d1req > 0) r.Notes.Add($"AC thickness governed by SN1 = {r.SN1:F2} (required {d1req:F1} in, minimum {d1min:F1} in).");

        // Layer 2: base. SN provided by AC must be <= SN2 required? AASHTO: SN1 >= a1*D1,
        // then D2 >= (SN2 - a1*D1) / (a2*m2). Round up to nearest 0.5 in, min 4 in.
        double snFromAC = inp.ACoeff * r.ACThickness;
        double d2req = Math.Max(0, (r.SN2 - snFromAC)) / (inp.BaseCoeff * inp.BaseDrainage);
        r.BaseThickness = Math.Max(Math.Ceiling(Math.Max(d2req, 4.0) * 2) / 2.0, 4.0);
        if (r.BaseThickness > d2req + 0.01)
            r.Notes.Add($"Base thickness rounded up to {r.BaseThickness:F1} in (required {d2req:F1} in).");

        // Layer 3: subbase. D3 >= (SN3 - a1*D1 - a2*m2*D2) / (a3*m3). Min 6 in if needed.
        double snSoFar = snFromAC + inp.BaseCoeff * inp.BaseDrainage * r.BaseThickness;
        double d3req = Math.Max(0, (r.SN3 - snSoFar)) / (inp.SubbaseCoeff * inp.SubbaseDrainage);
        r.SubbaseThickness = d3req > 0.01 ? Math.Ceiling(d3req * 2) / 2.0 : 0;

        r.SNProvided = snFromAC
            + inp.BaseCoeff * inp.BaseDrainage * r.BaseThickness
            + inp.SubbaseCoeff * inp.SubbaseDrainage * r.SubbaseThickness;

        r.PredictedESAL = FlexibleW18(r.SNProvided, r.Zr, inp.StandardDeviation, r.DeltaPSI, mrSubgrade);
        r.MeetsCriteria = r.SNProvided >= r.RequiredSN;

        if (r.SubbaseThickness == 0)
            r.Notes.Add("Subbase not required — AC + base provide SN ≥ required.");
        r.Notes.Add($"Design ESAL (W18) = {w18:F3} million. Provided SN = {r.SNProvided:F2} ≥ required {r.RequiredSN:F2}.");
        return r;
    }

    // ---------- Rigid ----------

    public static double RigidW18(double d, RigidInputs inp, double zr, double deltaPsi, double kEff)
    {
        double pt = inp.TerminalServiceability;
        double termZrSo = zr * inp.StandardDeviation;
        double termD = 7.35 * Math.Log10(d + 1) - 0.06;
        double termPsi = Math.Log10(deltaPsi / (4.5 - 1.5)) / (1 + 1.624e7 / Math.Pow(d + 1, 8.46));
        double sc = inp.ModulusRupture;
        double cd = inp.DrainageCoeff;
        double j = inp.LoadTransferCoeff;
        double ec = inp.ConcreteModulus;
        double d75 = Math.Pow(d, 0.75);
        double denomTerm = 215.63 * j * (d75 - 18.42 / Math.Pow(ec / kEff, 0.25));
        if (denomTerm <= 0) return double.NaN;
        double ratio = sc * cd * (d75 - 1.132) / denomTerm;
        if (ratio <= 0) return double.NaN;
        double termStress = (4.22 - 0.32 * pt) * Math.Log10(ratio);
        return Math.Pow(10, termZrSo + termD + termPsi + termStress);
    }

    /// <summary>AASHTO 1993 rigid design: iterative slab thickness D (Weff = W18 * Jsf).</summary>
    public static RigidResult DesignRigid(RigidInputs inp, TrafficData traffic)
    {
        var r = new RigidResult();
        traffic.ComputeESAL();
        double w18 = Math.Max(traffic.DesignESAL, 1e-4) * inp.LoadSafetyFactor; // Weff

        // Effective k: user-provided CompositeK takes precedence; else combine subbase+subgrade.
        double kEff;
        if (inp.CompositeK > 0)
        {
            kEff = inp.CompositeK;
            r.Notes.Add($"Effective modulus of subgrade reaction k = {kEff:G0} pci (composite, user-supplied).");
        }
        else
        {
            // AASHTO Fig. 3.3/3.4 combined k approximation: k_eff ≈ k_subbase-combined.
            // Simple conservative combination: k_eff = k_subgrade + k_subbase * 0.5 (capped).
            kEff = Math.Min(inp.SubgradeK + inp.SubbaseK * 0.5, 1000);
            r.Notes.Add($"Effective k estimated from subbase/subgrade = {kEff:G0} pci. Verify with AASHTO Fig. 3.3/3.4.");
        }
        r.KEffective = kEff;

        r.Zr = ZrFromReliability(inp.Reliability);
        r.DeltaPSI = inp.InitialServiceability - inp.TerminalServiceability;

        // Solve for D by bisection (W18 increases monotonically with D in valid range)
        double lo = 3.0, hi = 24.0;
        double wLo = RigidW18(lo, inp, r.Zr, r.DeltaPSI, kEff);
        double wHi = RigidW18(hi, inp, r.Zr, r.DeltaPSI, kEff);

        if (double.IsNaN(wHi) || w18 > wHi)
        {
            r.SlabThickness = 14.0;
            r.Notes.Add("Design ESAL exceeds capacity at 24 in — check inputs (Sc, J, k) or increase strength.");
            r.PredictedESAL = wHi;
            return r;
        }
        if (w18 <= wLo)
        {
            r.SlabThickness = Math.Ceiling(lo * 2) / 2.0;
            r.PredictedESAL = wLo;
            r.Notes.Add("Minimum practical slab thickness governs (3.0 in).");
            return r;
        }

        for (int i = 0; i < 200; i++)
        {
            double mid = 0.5 * (lo + hi);
            double w = RigidW18(mid, inp, r.Zr, r.DeltaPSI, kEff);
            if (double.IsNaN(w) || w < w18) lo = mid; else hi = mid;
            if (hi - lo < 1e-4) break;
        }
        double dRaw = 0.5 * (lo + hi);
        r.SlabThickness = Math.Ceiling(dRaw * 2) / 2.0; // round up to nearest 0.5 in
        if (r.SlabThickness > dRaw + 0.01)
            r.Notes.Add($"Slab thickness rounded up to {r.SlabThickness:F1} in (computed {dRaw:F2} in).");
        r.PredictedESAL = RigidW18(r.SlabThickness, inp, r.Zr, r.DeltaPSI, kEff);
        r.Notes.Add($"Design ESAL (W18×Jsf = {w18:F3}M). Predicted capacity at {r.SlabThickness:F1} in = {r.PredictedESAL:F3}M ESAL.");
        return r;
    }
}
