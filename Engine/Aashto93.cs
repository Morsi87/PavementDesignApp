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
/// Note: W18 in the AASHTO equations is total 18-kip ESALs (not millions).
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

    // ---------- Flexible ----------

    /// <summary>Returns predicted W18 in total ESALs (not millions).</summary>
    public static double FlexibleW18(double sn, double zr, double so, double deltaPsi, double mr)
    {
        double term1 = zr * so;
        double term2 = 9.36 * Math.Log10(sn + 1);
        double term3 = -0.20;
        double numerator = Math.Log10(Math.Max(deltaPsi, 0.1) / (4.2 - 1.5));
        double denominator = 0.40 + 1094.0 / Math.Pow(sn + 1, 5.19);
        double term4 = numerator / denominator;
        double term5 = 2.32 * Math.Log10(Math.Max(mr, 100)) - 8.07;
        return Math.Pow(10, term1 + term2 + term3 + term4 + term5);
    }

    /// <summary>Solve required SN for a given W18 (in millions) by robust bisection on log10(W18).</summary>
    public static double SolveSN(double w18Millions, double zr, double so, double deltaPsi, double mr)
    {
        double target = Math.Log10(Math.Max(w18Millions * 1e6, 1.0));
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
    /// </summary>
    public static FlexibleResult DesignFlexible(FlexibleInputs inp, TrafficData traffic)
    {
        var r = new FlexibleResult();
        traffic.ComputeESAL();
        double w18Millions = Math.Max(traffic.DesignESAL, 1e-4);
        r.DesignESAL = w18Millions;

        double mrSubgrade = inp.ResilientModulus > 0
            ? inp.ResilientModulus
            : Math.Max(1500.0 * inp.SubgradeCBR, 1500.0); // AASHTO 93 correlation Mr(psi) = 1500*CBR (CBR <= 10)
        r.ResilientModulusUsed = mrSubgrade;
        if (inp.ResilientModulus <= 0 && inp.SubgradeCBR > 10)
            r.Notes.Add("Note: Mr = 1500×CBR correlation is valid for CBR ≤ 10; measured Mr recommended above that.");
        if (inp.ResilientModulus <= 0)
            r.Notes.Add($"Resilient modulus estimated as Mr = 1500 × CBR = {mrSubgrade:N0} psi.");

        r.Zr = ZrFromReliability(inp.Reliability);
        r.DeltaPSI = Math.Max(inp.InitialServiceability - inp.TerminalServiceability, 0.1);
        if (inp.InitialServiceability <= inp.TerminalServiceability)
            r.Notes.Add("Warning: Initial serviceability must exceed terminal serviceability; clamped ΔPSI to 0.1.");

        double a1 = Math.Max(inp.ACoeff, 0.05);
        double a2m2 = Math.Max(inp.BaseCoeff * inp.BaseDrainage, 0.02);
        double a3m3 = Math.Max(inp.SubbaseCoeff * inp.SubbaseDrainage, 0.02);
        r.ACoeffUsed = a1;
        r.BaseEffectiveCoeff = a2m2;
        r.SubbaseEffectiveCoeff = a3m3;

        // Required SN over subgrade
        r.SN3 = SolveSN(w18Millions, r.Zr, inp.StandardDeviation, r.DeltaPSI, mrSubgrade);

        // Required SN over subbase (typical granular subbase Mr ~ 15,000 psi)
        double mrSubbase = Math.Max(mrSubgrade * 1.5, 15000);
        r.SN2 = SolveSN(w18Millions, r.Zr, inp.StandardDeviation, r.DeltaPSI, mrSubbase);

        // Required SN over base (typical granular base Mr ~ 30,000 psi)
        double mrBase = Math.Max(mrSubbase * 1.5, 30000);
        r.SN1 = SolveSN(w18Millions, r.Zr, inp.StandardDeviation, r.DeltaPSI, mrBase);

        r.RequiredSN = r.SN3;

        // Layer 1: asphalt concrete. Minimum per AASHTO Table 2.5 guidance.
        double d1min = w18Millions < 0.05 ? 2.0 : w18Millions < 0.15 ? 2.5 : w18Millions < 0.5 ? 3.0 : w18Millions < 2.0 ? 3.5 : 4.0;
        double d1req = r.SN1 / a1;
        r.ACThickness = Math.Max(Math.Ceiling(Math.Max(d1req, d1min) * 2) / 2.0, d1min);
        r.Notes.Add($"AC thickness governed by SN1 = {r.SN1:F2} (required {d1req:F2} in, minimum {d1min:F1} in) → {r.ACThickness:F1} in.");

        // Layer 2: base. D2 >= (SN2 - a1*D1) / (a2*m2). Round up to nearest 0.5 in, min 4 in.
        double snFromAC = a1 * r.ACThickness;
        double d2req = Math.Max(0, r.SN2 - snFromAC) / a2m2;
        r.BaseThickness = Math.Max(Math.Ceiling(Math.Max(d2req, 4.0) * 2) / 2.0, 4.0);
        if (r.BaseThickness > d2req + 0.01)
            r.Notes.Add($"Base thickness set to {r.BaseThickness:F1} in (required {d2req:F2} in, minimum 4.0 in).");

        // Layer 3: subbase. D3 >= (SN3 - a1*D1 - a2*m2*D2) / (a3*m3). Min 4 in if required.
        double snSoFar = snFromAC + a2m2 * r.BaseThickness;
        double d3req = Math.Max(0, r.SN3 - snSoFar) / a3m3;
        r.SubbaseThickness = d3req > 0.01 ? Math.Max(Math.Ceiling(d3req * 2) / 2.0, 4.0) : 0;

        r.SNProvided = snFromAC
            + a2m2 * r.BaseThickness
            + a3m3 * r.SubbaseThickness;

        r.PredictedESAL = FlexibleW18(r.SNProvided, r.Zr, inp.StandardDeviation, r.DeltaPSI, mrSubgrade) / 1e6;
        r.MeetsCriteria = r.SNProvided + 1e-6 >= r.RequiredSN;

        if (r.SubbaseThickness == 0)
            r.Notes.Add("Subbase not required — AC + base provide SN ≥ required.");
        else
            r.Notes.Add($"Subbase thickness set to {r.SubbaseThickness:F1} in (required {d3req:F2} in).");

        r.Notes.Add($"Design ESAL (W18) = {w18Millions:F3} M. Provided SN = {r.SNProvided:F2} vs required {r.RequiredSN:F2}.");
        r.Notes.Add($"Predicted capacity at provided SN = {r.PredictedESAL:F3} M ESAL.");
        return r;
    }

    // ---------- Rigid ----------

    /// <summary>Returns predicted W18 in total ESALs (not millions).</summary>
    public static double RigidW18(double d, RigidInputs inp, double zr, double deltaPsi, double kEff)
    {
        double pt = inp.TerminalServiceability;
        double termZrSo = zr * inp.StandardDeviation;
        double termD = 7.35 * Math.Log10(d + 1) - 0.06;
        double termPsi = Math.Log10(Math.Max(deltaPsi, 0.1) / (4.5 - 1.5)) / (1 + 1.624e7 / Math.Pow(d + 1, 8.46));
        double sc = Math.Max(inp.ModulusRupture, 100);
        double cd = Math.Max(inp.DrainageCoeff, 0.1);
        double j = Math.Max(inp.LoadTransferCoeff, 0.5);
        double ec = Math.Max(inp.ConcreteModulus, 100000);
        double d75 = Math.Pow(d, 0.75);
        double denomTerm = 215.63 * j * (d75 - 18.42 / Math.Pow(ec / Math.Max(kEff, 10), 0.25));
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
        double w18Millions = Math.Max(traffic.DesignESAL, 1e-4) * Math.Max(inp.LoadSafetyFactor, 0.1);
        double w18Raw = w18Millions * 1e6;
        r.DesignESAL = w18Millions;

        // Effective k: user-provided CompositeK takes precedence; else combine subbase+subgrade.
        double kEff;
        if (inp.CompositeK > 0)
        {
            kEff = inp.CompositeK;
            r.Notes.Add($"Effective modulus of subgrade reaction k = {kEff:N0} pci (composite, user-supplied).");
        }
        else
        {
            kEff = Math.Clamp(inp.SubgradeK + inp.SubbaseK * 0.5, 25, 1000);
            r.Notes.Add($"Effective k estimated from subbase/subgrade = {kEff:N0} pci. Verify with AASHTO Fig. 3.3/3.4.");
        }
        r.KEffective = kEff;

        r.Zr = ZrFromReliability(inp.Reliability);
        r.DeltaPSI = Math.Max(inp.InitialServiceability - inp.TerminalServiceability, 0.1);
        if (inp.InitialServiceability <= inp.TerminalServiceability)
            r.Notes.Add("Warning: Initial serviceability must exceed terminal serviceability; clamped ΔPSI to 0.1.");

        // Solve for D by bisection (W18 increases monotonically with D in valid range)
        double lo = 4.0, hi = 24.0;
        double wLo = RigidW18(lo, inp, r.Zr, r.DeltaPSI, kEff);
        double wHi = RigidW18(hi, inp, r.Zr, r.DeltaPSI, kEff);

        if (double.IsNaN(wHi) || w18Raw > wHi)
        {
            r.SlabThickness = hi;
            r.Notes.Add("Design ESAL exceeds capacity at 24.0 in — check inputs (Sc', J, k) or increase concrete strength.");
            r.PredictedESAL = double.IsNaN(wHi) ? 0 : wHi / 1e6;
            return r;
        }
        if (!double.IsNaN(wLo) && w18Raw <= wLo)
        {
            r.SlabThickness = Math.Ceiling(lo * 2) / 2.0;
            r.PredictedESAL = wLo / 1e6;
            r.Notes.Add($"Minimum practical slab thickness governs ({r.SlabThickness:F1} in).");
            r.Notes.Add($"Design ESAL (W18×Jsf = {w18Millions:F3} M). Predicted capacity = {r.PredictedESAL:F3} M ESAL.");
            return r;
        }

        for (int i = 0; i < 200; i++)
        {
            double mid = 0.5 * (lo + hi);
            double w = RigidW18(mid, inp, r.Zr, r.DeltaPSI, kEff);
            if (double.IsNaN(w) || w < w18Raw) lo = mid; else hi = mid;
            if (hi - lo < 1e-4) break;
        }
        double dRaw = 0.5 * (lo + hi);
        r.SlabThickness = Math.Ceiling(dRaw * 2) / 2.0; // round up to nearest 0.5 in
        if (r.SlabThickness > dRaw + 0.01)
            r.Notes.Add($"Slab thickness rounded up to {r.SlabThickness:F1} in (computed {dRaw:F2} in).");
        r.PredictedESAL = RigidW18(r.SlabThickness, inp, r.Zr, r.DeltaPSI, kEff) / 1e6;
        r.Notes.Add($"Design ESAL (W18×Jsf = {w18Millions:F3} M). Predicted capacity at {r.SlabThickness:F1} in = {r.PredictedESAL:F3} M ESAL.");
        return r;
    }
}
