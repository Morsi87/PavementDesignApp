using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PavementDesignApp.Models;

public enum DesignMethod
{
    Flexible,
    Rigid,
    PcaRigid,
    MepdgLite
}

public class TrafficData : INotifyPropertyChanged
{
    private double _annualTruckVolume = 50000;      // trucks/year (both directions)
    private double _directionalDistribution = 50;   // % in design lane direction
    private double _laneDistribution = 100;         // % in design lane
    private int _designPeriodYears = 20;
    private double _growthRate = 2.0;               // % annual growth
    private double _truckFactor = 0.8;              // ESAL per truck
    private double _designESAL;                     // computed, in millions (W18)

    public TrafficData()
    {
        ComputeESAL();
    }

    public double AnnualTruckVolume
    {
        get => _annualTruckVolume;
        set { _annualTruckVolume = value; OnPropertyChanged(); ComputeESAL(); }
    }

    public double DirectionalDistribution
    {
        get => _directionalDistribution;
        set { _directionalDistribution = value; OnPropertyChanged(); ComputeESAL(); }
    }

    public double LaneDistribution
    {
        get => _laneDistribution;
        set { _laneDistribution = value; OnPropertyChanged(); ComputeESAL(); }
    }

    public int DesignPeriodYears
    {
        get => _designPeriodYears;
        set { _designPeriodYears = value; OnPropertyChanged(); ComputeESAL(); }
    }

    public double GrowthRate
    {
        get => _growthRate;
        set { _growthRate = value; OnPropertyChanged(); ComputeESAL(); }
    }

    public double TruckFactor
    {
        get => _truckFactor;
        set { _truckFactor = value; OnPropertyChanged(); ComputeESAL(); }
    }

    public double DesignESAL
    {
        get => _designESAL;
        set { _designESAL = value; OnPropertyChanged(); }
    }

    public void ComputeESAL()
    {
        double years = Math.Max(DesignPeriodYears, 1);
        double g = GrowthRate / 100.0;
        double growthFactor = Math.Abs(g) > 1e-9 ? ((Math.Pow(1 + g, years) - 1) / g) : years;
        DesignESAL = (Math.Max(AnnualTruckVolume, 0) * growthFactor
                      * Math.Clamp(DirectionalDistribution, 0, 100) / 100.0
                      * Math.Clamp(LaneDistribution, 0, 100) / 100.0
                      * Math.Max(TruckFactor, 0)) / 1e6;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class FlexibleInputs
{
    public double SubgradeCBR { get; set; } = 8.0;
    public double ResilientModulus { get; set; } = 12000;
    public double Reliability { get; set; } = 90;
    public double StandardDeviation { get; set; } = 0.45;
    public double InitialServiceability { get; set; } = 4.2;
    public double TerminalServiceability { get; set; } = 2.5;
    public double ACoeff { get; set; } = 0.44;
    public double BaseCoeff { get; set; } = 0.14;
    public double SubbaseCoeff { get; set; } = 0.11;
    public double BaseDrainage { get; set; } = 1.0;
    public double SubbaseDrainage { get; set; } = 1.0;
}

public class RigidInputs
{
    public double ModulusRupture { get; set; } = 650;
    public double ConcreteModulus { get; set; } = 4000000;
    public double PoissonRatio { get; set; } = 0.15;
    public double CompositeK { get; set; } = 200;
    public double SubbaseK { get; set; } = 0;
    public double SubgradeK { get; set; } = 0;
    public double LoadSafetyFactor { get; set; } = 1.1;
    public double LoadTransferCoeff { get; set; } = 3.2;
    public double DrainageCoeff { get; set; } = 1.0;
    public double Reliability { get; set; } = 90;
    public double StandardDeviation { get; set; } = 0.35;
    public double InitialServiceability { get; set; } = 4.5;
    public double TerminalServiceability { get; set; } = 2.5;
}

public class PcaRigidInputs
{
    public double ModulusRupture { get; set; } = 650;        // Sc' (psi)
    public double ConcreteModulus { get; set; } = 4000000;   // Ec (psi)
    public double PoissonRatio { get; set; } = 0.15;
    public double SubgradeK { get; set; } = 150;             // Composite k (pci)
    public bool HasDowels { get; set; } = true;
    public bool HasConcreteShoulder { get; set; } = false;
    public double LoadSafetyFactor { get; set; } = 1.1;      // 1.0 residential, 1.1 arterial, 1.2 interstate
    public double SingleAxleLoadKips { get; set; } = 18.0;   // kips
    public double TandemAxleLoadKips { get; set; } = 36.0;   // kips
    public double AnnualSingleAxles { get; set; } = 25000;   // design lane axles/yr
    public double AnnualTandemAxles { get; set; } = 15000;   // design lane axles/yr
    public int DesignPeriodYears { get; set; } = 20;
    public double GrowthRate { get; set; } = 2.0;            // %/yr
}

public class MepdgLiteInputs
{
    public double ACThickness { get; set; } = 5.0;           // in
    public double ACModulus { get; set; } = 450000;          // E1 (psi)
    public double ACAirVoids { get; set; } = 7.0;            // Va (%)
    public double ACEffectiveBinder { get; set; } = 11.0;    // Vbe (%)
    public double BaseThickness { get; set; } = 8.0;         // in
    public double BaseModulus { get; set; } = 30000;         // E2 (psi)
    public double SubbaseThickness { get; set; } = 6.0;      // in
    public double SubbaseModulus { get; set; } = 15000;      // E3 (psi)
    public double SubgradeModulus { get; set; } = 10000;     // Mr (psi)
    public double WheelLoadLbs { get; set; } = 9000;         // lbs (half of 18-kip axle)
    public double TirePressurePsi { get; set; } = 100;       // psi
    public double Reliability { get; set; } = 90;            // %
}

public class LccaInputs
{
    public int AnalysisPeriodYears { get; set; } = 40;
    public double DiscountRatePercent { get; set; } = 4.0;
    public double LaneMiles { get; set; } = 2.0;
    public double LaneWidthFt { get; set; } = 12.0;

    // Flexible unit costs ($ per sq.yd per inch thickness)
    public double AcCostPerSqYdIn { get; set; } = 4.50;
    public double BaseCostPerSqYdIn { get; set; } = 1.10;
    public double SubbaseCostPerSqYdIn { get; set; } = 0.75;
    public int FlexibleRehabYear { get; set; } = 15;
    public double FlexibleRehabCostPerSqYd { get; set; } = 18.0;
    public double FlexibleAnnualMaintPerLaneMile { get; set; } = 2500;

    // Rigid unit costs ($ per sq.yd per inch thickness)
    public double PccCostPerSqYdIn { get; set; } = 7.20;
    public double RigidSubbaseCostPerSqYd { get; set; } = 5.00;
    public int RigidRehabYear { get; set; } = 25;
    public double RigidRehabCostPerSqYd { get; set; } = 12.0;
    public double RigidAnnualMaintPerLaneMile { get; set; } = 1200;
}

public class FlexibleResult
{
    public double RequiredSN { get; set; }
    public double ResilientModulusUsed { get; set; }
    public double Zr { get; set; }
    public double DeltaPSI { get; set; }
    public double SN1 { get; set; }
    public double SN2 { get; set; }
    public double SN3 { get; set; }
    public double ACThickness { get; set; }
    public double BaseThickness { get; set; }
    public double SubbaseThickness { get; set; }
    public double ACoeffUsed { get; set; }
    public double BaseEffectiveCoeff { get; set; }
    public double SubbaseEffectiveCoeff { get; set; }
    public double SNProvided { get; set; }
    public double DesignESAL { get; set; }
    public double PredictedESAL { get; set; }
    public bool MeetsCriteria { get; set; }
    public List<string> Notes { get; set; } = new();
}

public class RigidResult
{
    public double SlabThickness { get; set; }
    public double DeltaPSI { get; set; }
    public double Zr { get; set; }
    public double DesignESAL { get; set; }
    public double PredictedESAL { get; set; }
    public double KEffective { get; set; }
    public List<string> Notes { get; set; } = new();
}

public class PcaRigidResult
{
    public double SlabThickness { get; set; }
    public double RadiusOfRelativeStiffness { get; set; }    // l (in)
    public double WestergaardInteriorStress { get; set; }    // psi
    public double WestergaardEdgeStress { get; set; }        // psi
    public double WestergaardCornerStress { get; set; }      // psi
    public double WestergaardDeflectionMils { get; set; }    // mils
    public double StressRatioSingle { get; set; }
    public double StressRatioTandem { get; set; }
    public double FatigueDamagePercent { get; set; }
    public double ErosionDamagePercent { get; set; }
    public string GoverningCriterion { get; set; } = "Fatigue";
    public bool MeetsCriteria { get; set; }
    public List<string> Notes { get; set; } = new();
}

public class MepdgLiteResult
{
    public double ACThickness { get; set; }
    public double BaseThickness { get; set; }
    public double SubbaseThickness { get; set; }
    public double TensileStrainMicro { get; set; }           // microstrain (bottom of AC)
    public double CompressiveStrainMicro { get; set; }       // microstrain (top of subgrade)
    public double SurfaceDeflectionMils { get; set; }        // mils
    public double DesignESAL { get; set; }                   // millions
    public double FatigueLifeESAL { get; set; }              // millions (Nf)
    public double RuttingLifeESAL { get; set; }              // millions (Nd)
    public double FatigueDamageRatio { get; set; }           // W18 / Nf
    public double RuttingDamageRatio { get; set; }           // W18 / Nd
    public double PredictedFatigueCrackingPct { get; set; }  // % lane area
    public double PredictedTotalRuttingIn { get; set; }      // inches
    public string GoverningMode { get; set; } = "Adequate";
    public bool MeetsCriteria { get; set; }
    public List<string> Notes { get; set; } = new();
}

public class LccaResult
{
    public double TotalAreaSqYd { get; set; }
    public double FlexibleACIn { get; set; }
    public double FlexibleBaseIn { get; set; }
    public double FlexibleSubbaseIn { get; set; }
    public double RigidSlabIn { get; set; }
    public double FlexibleInitialCost { get; set; }
    public double FlexibleRehabPV { get; set; }
    public double FlexibleMaintPV { get; set; }
    public double FlexibleSalvagePV { get; set; }
    public double FlexibleNPV { get; set; }
    public double FlexibleEUAC { get; set; }
    public double RigidInitialCost { get; set; }
    public double RigidRehabPV { get; set; }
    public double RigidMaintPV { get; set; }
    public double RigidSalvagePV { get; set; }
    public double RigidNPV { get; set; }
    public double RigidEUAC { get; set; }
    public double NpvSavings { get; set; }
    public string RecommendedAlternative { get; set; } = "";
    public List<string> Notes { get; set; } = new();
}

public class PavementProject
{
    public string ProjectName { get; set; } = "New Pavement Design";
    public string Location { get; set; } = "";
    public string Designer { get; set; } = "";
    public DateTime DateCreated { get; set; } = DateTime.Today;
    public DesignMethod Method { get; set; } = DesignMethod.Flexible;

    public TrafficData Traffic { get; set; } = new();
    public FlexibleInputs Flexible { get; set; } = new();
    public RigidInputs Rigid { get; set; } = new();
    public PcaRigidInputs PcaRigid { get; set; } = new();
    public MepdgLiteInputs MepdgLite { get; set; } = new();
    public LccaInputs Lcca { get; set; } = new();

    public FlexibleResult? FlexibleResult { get; set; }
    public RigidResult? RigidResult { get; set; }
    public PcaRigidResult? PcaRigidResult { get; set; }
    public MepdgLiteResult? MepdgLiteResult { get; set; }
    public LccaResult? LccaResult { get; set; }
}
