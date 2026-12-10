using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PavementDesignApp.Models;

public enum DesignMethod
{
    Flexible,
    Rigid,
    PcaRigid,
    MepdgLite,
    Shc308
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

public class Shc308Inputs : INotifyPropertyChanged
{
    private string _vehiclePreset = "20-ton 2-Axle Single Unit (7t + 13t)";
    private string _region = "Central (Riyadh) — PG 76-10";
    private string _facilityClass = "Arterial / Industrial Access";
    private double _subgradeCBR = 10.0;              // KSA prepared subgrade minimum (10% - 15%)
    private double _adtt = 150;                      // Heavy vehicles/day (both directions)
    private int _designPeriodYears = 20;
    private double _growthRate = 3.5;                // %/yr (typical KSA 3-4%)
    private double _directionalDistribution = 50.0;  // %
    private double _laneDistribution = 100.0;        // %
    private double _frontAxleTons = 7.0;             // single axle (metric tons)
    private double _rearAxleTons = 13.0;             // single or tandem (metric tons)
    private bool _rearIsTandem = false;              // false = 2-axle single unit, true = 3-axle tandem
    private double _thirdAxleTons = 0.0;             // optional second tandem (for 5-axle semi)
    private double _reliability = 90.0;              // %
    private double _standardDeviation = 0.45;
    private double _acModulusPsi = 450000;           // E1 (psi)
    private double _baseModulusPsi = 30000;          // E2 (psi)
    private double _subbaseModulusPsi = 15000;       // E3 (psi)

    public string VehiclePreset { get => _vehiclePreset; set { _vehiclePreset = value; OnPropertyChanged(); } }
    public string Region { get => _region; set { _region = value; OnPropertyChanged(); } }
    public string FacilityClass { get => _facilityClass; set { _facilityClass = value; OnPropertyChanged(); } }
    public double SubgradeCBR { get => _subgradeCBR; set { _subgradeCBR = value; OnPropertyChanged(); } }
    public double ADTT { get => _adtt; set { _adtt = value; OnPropertyChanged(); } }
    public int DesignPeriodYears { get => _designPeriodYears; set { _designPeriodYears = value; OnPropertyChanged(); } }
    public double GrowthRate { get => _growthRate; set { _growthRate = value; OnPropertyChanged(); } }
    public double DirectionalDistribution { get => _directionalDistribution; set { _directionalDistribution = value; OnPropertyChanged(); } }
    public double LaneDistribution { get => _laneDistribution; set { _laneDistribution = value; OnPropertyChanged(); } }
    public double FrontAxleTons { get => _frontAxleTons; set { _frontAxleTons = value; OnPropertyChanged(); } }
    public double RearAxleTons { get => _rearAxleTons; set { _rearAxleTons = value; OnPropertyChanged(); } }
    public bool RearIsTandem { get => _rearIsTandem; set { _rearIsTandem = value; OnPropertyChanged(); } }
    public double ThirdAxleTons { get => _thirdAxleTons; set { _thirdAxleTons = value; OnPropertyChanged(); } }
    public double Reliability { get => _reliability; set { _reliability = value; OnPropertyChanged(); } }
    public double StandardDeviation { get => _standardDeviation; set { _standardDeviation = value; OnPropertyChanged(); } }
    public double ACModulusPsi { get => _acModulusPsi; set { _acModulusPsi = value; OnPropertyChanged(); } }
    public double BaseModulusPsi { get => _baseModulusPsi; set { _baseModulusPsi = value; OnPropertyChanged(); } }
    public double SubbaseModulusPsi { get => _subbaseModulusPsi; set { _subbaseModulusPsi = value; OnPropertyChanged(); } }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class Shc308Result
{
    public string RecommendedBinderPG { get; set; } = "PG 76-10";
    public double FrontAxleLEF { get; set; }
    public double RearAxleLEF { get; set; }
    public double ThirdAxleLEF { get; set; }
    public double TruckFactor { get; set; }          // Total ESAL per truck
    public double GrowthFactor { get; set; }
    public double DesignESAL { get; set; }           // Millions (W18)
    public double SubgradeMrPsi { get; set; }

    // Empirical (AASHTO 1993) + SHC 308 Catalogue minimums
    public double RequiredSN { get; set; }
    public double ProvidedSN { get; set; }
    public double WearingCourseMm { get; set; }      // HMA Wearing Course (mm)
    public double BituminousBaseMm { get; set; }     // HMA Base Course (mm)
    public double TotalAcMm { get; set; }            // Total AC (mm)
    public double GranularBaseMm { get; set; }       // Aggregate Base (mm)
    public double SubbaseMm { get; set; }            // Granular Subbase (mm)
    public double TotalAcIn { get; set; }
    public double GranularBaseIn { get; set; }
    public double SubbaseIn { get; set; }

    // Mechanistic-Empirical Verification (MEPDG Lite)
    public double TensileStrainMicro { get; set; }
    public double CompressiveStrainMicro { get; set; }
    public double FatigueLifeESAL { get; set; }
    public double RuttingLifeESAL { get; set; }
    public double FatigueDamageRatio { get; set; }
    public double RuttingDamageRatio { get; set; }
    public double PredictedRuttingMm { get; set; }
    public double PredictedCrackingPct { get; set; }

    public bool EmpiricalPass { get; set; }
    public bool MechanisticPass { get; set; }
    public bool MeetsCriteria { get; set; }
    public List<string> Notes { get; set; } = new();
}

public enum AxleLoadStandard
{
    Aashto80kN,
    Eu100kN,
    Lcpc130kN
}

public enum AxleConfiguration
{
    Single,
    Tandem,
    Tridem
}

public enum WheelType
{
    Dual,
    Single
}

public class AxleLoadItem : INotifyPropertyChanged
{
    private string _description = "20t Truck — Rear Single";
    private AxleConfiguration _axleConfig = AxleConfiguration.Single;
    private WheelType _wheelConfig = WheelType.Dual;
    private double _axleLoadKn = 127.5;
    private double _tireWidthCm = 25.0;
    private double _passes = 500000;
    private double _lef;
    private double _equivalentPasses;

    public string Description { get => _description; set { _description = value; OnPropertyChanged(); } }
    public AxleConfiguration AxleConfig { get => _axleConfig; set { _axleConfig = value; OnPropertyChanged(); } }
    public WheelType WheelConfig { get => _wheelConfig; set { _wheelConfig = value; OnPropertyChanged(); } }
    public double AxleLoadKn { get => _axleLoadKn; set { _axleLoadKn = value; OnPropertyChanged(); OnPropertyChanged(nameof(AxleLoadTons)); } }
    public double AxleLoadTons
    {
        get => Math.Round(_axleLoadKn / 9.80665, 2);
        set { _axleLoadKn = Math.Round(value * 9.80665, 1); OnPropertyChanged(); OnPropertyChanged(nameof(AxleLoadKn)); }
    }
    public double TireWidthCm { get => _tireWidthCm; set { _tireWidthCm = value; OnPropertyChanged(); } }
    public double Passes { get => _passes; set { _passes = value; OnPropertyChanged(); } }
    public double LEF { get => _lef; set { _lef = value; OnPropertyChanged(); } }
    public double EquivalentPasses { get => _equivalentPasses; set { _equivalentPasses = value; OnPropertyChanged(); } }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class AxleLoadInputs : INotifyPropertyChanged
{
    private AxleLoadStandard _standard = AxleLoadStandard.Aashto80kN;
    private double _damageExponent = 4.0;
    private double _ruttingLaneFactor = 1.0;

    public AxleLoadInputs()
    {
        Items = new ObservableCollection<AxleLoadItem>
        {
            new() { Description = "20t 2-Axle Truck — Front", AxleConfig = AxleConfiguration.Single, WheelConfig = WheelType.Single, AxleLoadKn = 68.7, TireWidthCm = 25, Passes = 600000 },
            new() { Description = "20t 2-Axle Truck — Rear", AxleConfig = AxleConfiguration.Single, WheelConfig = WheelType.Dual, AxleLoadKn = 127.5, TireWidthCm = 25, Passes = 600000 },
            new() { Description = "Concrete Mixer — Rear Tandem", AxleConfig = AxleConfiguration.Tandem, WheelConfig = WheelType.Dual, AxleLoadKn = 157.0, TireWidthCm = 25, Passes = 250000 },
            new() { Description = "Light Passenger Vehicles", AxleConfig = AxleConfiguration.Single, WheelConfig = WheelType.Single, AxleLoadKn = 10.0, TireWidthCm = 20, Passes = 2000000 }
        };
    }

    public AxleLoadStandard Standard { get => _standard; set { _standard = value; OnPropertyChanged(); } }
    public double DamageExponent { get => _damageExponent; set { _damageExponent = value; OnPropertyChanged(); } }
    public double RuttingLaneFactor { get => _ruttingLaneFactor; set { _ruttingLaneFactor = value; OnPropertyChanged(); } }
    public ObservableCollection<AxleLoadItem> Items { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class AxleLoadResult
{
    public string ReferenceStandardName { get; set; } = "AASHTO (80 kN)";
    public double ReferenceAxleKn { get; set; } = 80.0;
    public double DamageExponent { get; set; } = 4.0;
    public double TotalRawPasses { get; set; }
    public double TotalEquivalentPasses { get; set; }
    public double Equivalent80kN_ESAL_Millions { get; set; }
    public double Equivalent100kN_EU_Millions { get; set; }
    public double Equivalent130kN_LCPC_Millions { get; set; }
    public double WeightedAverageLEF { get; set; }
    public List<AxleLoadItem> ItemsSnapshot { get; set; } = new();
    public List<string> Notes { get; set; } = new();
}

public class GeogridInputs : INotifyPropertyChanged
{
    private string _geogridProduct = "Biaxial Geogrid — Standard (J = 0.48 m·N/°, LCR = 1.35)";
    // 1. PavedRoad (AASHTO 1993)
    private double _layerCoeffRatioLcr = 1.35;       // Base LCR (1.20 - 1.50 typical for Secugrid)
    private double _trafficBenefitRatioTbr = 3.0;    // TBR (2.0 - 4.5)
    private double _acThicknessMm = 100.0;           // Paved AC thickness (mm)

    // 2. UnpavedRoad (Modified Giroud-Han 2004)
    private double _subgradeCbr = 2.5;               // Soft subgrade CBR (%)
    private double _baseCbr = 80.0;                  // Crushed aggregate base CBR (%)
    private double _wheelLoadKn = 40.0;              // Single/dual wheel load P (kN, half of 80 kN axle)
    private double _tirePressureKpa = 550.0;         // Tire contact pressure p (kPa, ~80 psi)
    private double _allowableRutDepthMm = 75.0;      // Allowable surface rut depth s (mm)
    private double _unpavedPassesN = 10000;          // Equivalent axle passes N
    private double _apertureStabilityJ = 0.48;       // Geogrid aperture stability modulus J (m·N/°)

    // 3. Bearing Capacity & Ev2 Check
    private double _platformThicknessMm = 350.0;     // Proposed aggregate thickness h (mm)
    private double _targetSafetyFactor = 1.5;        // Min required FS
    private double _targetEv2Mpa = 100.0;            // Target plate load modulus Ev2 (MPa)

    public string GeogridProduct { get => _geogridProduct; set { _geogridProduct = value; OnPropertyChanged(); } }
    public double LayerCoeffRatioLcr { get => _layerCoeffRatioLcr; set { _layerCoeffRatioLcr = value; OnPropertyChanged(); } }
    public double TrafficBenefitRatioTbr { get => _trafficBenefitRatioTbr; set { _trafficBenefitRatioTbr = value; OnPropertyChanged(); } }
    public double AcThicknessMm { get => _acThicknessMm; set { _acThicknessMm = value; OnPropertyChanged(); } }
    public double SubgradeCbr { get => _subgradeCbr; set { _subgradeCbr = value; OnPropertyChanged(); } }
    public double BaseCbr { get => _baseCbr; set { _baseCbr = value; OnPropertyChanged(); } }
    public double WheelLoadKn { get => _wheelLoadKn; set { _wheelLoadKn = value; OnPropertyChanged(); } }
    public double TirePressureKpa { get => _tirePressureKpa; set { _tirePressureKpa = value; OnPropertyChanged(); } }
    public double AllowableRutDepthMm { get => _allowableRutDepthMm; set { _allowableRutDepthMm = value; OnPropertyChanged(); } }
    public double UnpavedPassesN { get => _unpavedPassesN; set { _unpavedPassesN = value; OnPropertyChanged(); } }
    public double ApertureStabilityJ { get => _apertureStabilityJ; set { _apertureStabilityJ = value; OnPropertyChanged(); } }
    public double PlatformThicknessMm { get => _platformThicknessMm; set { _platformThicknessMm = value; OnPropertyChanged(); } }
    public double TargetSafetyFactor { get => _targetSafetyFactor; set { _targetSafetyFactor = value; OnPropertyChanged(); } }
    public double TargetEv2Mpa { get => _targetEv2Mpa; set { _targetEv2Mpa = value; OnPropertyChanged(); } }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class GeogridResult
{
    public string ProductUsed { get; set; } = "";

    // 1. PavedRoad — AASHTO 1993
    public double PavedRequiredSN { get; set; }
    public double PavedUnreinforcedBaseMm { get; set; }
    public double PavedReinforcedBaseMm { get; set; }
    public double PavedBaseReductionPct { get; set; }
    public double PavedAggregateSavedM3PerKm { get; set; }
    public double PavedExtendedLifeESAL { get; set; }

    // 2. UnpavedRoad — Modified Giroud-Han (2004)
    public double SubgradeCuKpa { get; set; }
    public double UnpavedUnreinforcedMm { get; set; }
    public double UnpavedReinforcedMm { get; set; }
    public double UnpavedSavingsMm { get; set; }
    public double UnpavedSavingsPct { get; set; }

    // 3. Bearing Capacity & Ev2
    public double StressAtSubgradeUnreinfKpa { get; set; }
    public double StressAtSubgradeReinfKpa { get; set; }
    public double UltimateBearingUnreinfKpa { get; set; }
    public double UltimateBearingReinfKpa { get; set; }
    public double SafetyFactorUnreinf { get; set; }
    public double SafetyFactorReinf { get; set; }
    public double SurfaceEv2UnreinfMpa { get; set; }
    public double SurfaceEv2ReinfMpa { get; set; }
    public bool BearingPass { get; set; }
    public bool Ev2Pass { get; set; }

    public List<string> Notes { get; set; } = new();
}

public enum PavementDesignerType
{
    ParkingLot_ACI330,
    StreetRoad_StreetPave,
    Intermodal_Industrial
}

public class PavementDesignerInputs : INotifyPropertyChanged
{
    private PavementDesignerType _projectType = PavementDesignerType.ParkingLot_ACI330;
    private string _categoryPreset = "Parking Cat C — Commercial / Bus & Delivery (ADTT 100)";
    private string _subbaseType = "Granular Subbase (150 mm)";
    private double _subgradeCbr = 8.0;
    private double _flexuralStrengthSc = 650.0;      // Sc' (psi)
    private double _concreteModulusEc = 4000000.0;   // Ec (psi)
    private int _designLifeYears = 20;
    private double _reliability = 85.0;              // %
    private double _allowableCrackedPct = 15.0;      // % cracked slabs (StreetPave)
    private bool _hasEdgeSupport = true;             // Curb & gutter / tied shoulder
    private bool _hasDowels = false;
    private double _dailyTrucksAdtt = 100.0;         // For Parking / Street
    private double _heavyWheelLoadKips = 25.0;       // For Intermodal / Forklift / Reach Stacker
    private double _tirePressurePsi = 120.0;         // For Intermodal
    private double _totalHeavyPasses = 100000;       // For Intermodal

    public PavementDesignerType ProjectType { get => _projectType; set { _projectType = value; OnPropertyChanged(); } }
    public string CategoryPreset { get => _categoryPreset; set { _categoryPreset = value; OnPropertyChanged(); } }
    public string SubbaseType { get => _subbaseType; set { _subbaseType = value; OnPropertyChanged(); } }
    public double SubgradeCbr { get => _subgradeCbr; set { _subgradeCbr = value; OnPropertyChanged(); } }
    public double FlexuralStrengthSc { get => _flexuralStrengthSc; set { _flexuralStrengthSc = value; OnPropertyChanged(); } }
    public double ConcreteModulusEc { get => _concreteModulusEc; set { _concreteModulusEc = value; OnPropertyChanged(); } }
    public int DesignLifeYears { get => _designLifeYears; set { _designLifeYears = value; OnPropertyChanged(); } }
    public double Reliability { get => _reliability; set { _reliability = value; OnPropertyChanged(); } }
    public double AllowableCrackedPct { get => _allowableCrackedPct; set { _allowableCrackedPct = value; OnPropertyChanged(); } }
    public bool HasEdgeSupport { get => _hasEdgeSupport; set { _hasEdgeSupport = value; OnPropertyChanged(); } }
    public bool HasDowels { get => _hasDowels; set { _hasDowels = value; OnPropertyChanged(); } }
    public double DailyTrucksAdtt { get => _dailyTrucksAdtt; set { _dailyTrucksAdtt = value; OnPropertyChanged(); } }
    public double HeavyWheelLoadKips { get => _heavyWheelLoadKips; set { _heavyWheelLoadKips = value; OnPropertyChanged(); } }
    public double TirePressurePsi { get => _tirePressurePsi; set { _tirePressurePsi = value; OnPropertyChanged(); } }
    public double TotalHeavyPasses { get => _totalHeavyPasses; set { _totalHeavyPasses = value; OnPropertyChanged(); } }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class PavementDesignerResult
{
    public string ProjectTypeLabel { get; set; } = "";
    public string CategoryLabel { get; set; } = "";
    public double CompositeKPci { get; set; }
    public double RadiusOfRelativeStiffnessIn { get; set; }
    public double RequiredThicknessIn { get; set; }
    public double RequiredThicknessMm { get; set; }
    public double MaxJointSpacingFt { get; set; }
    public double MaxJointSpacingM { get; set; }
    public string DowelRecommendation { get; set; } = "";
    public double CriticalStressPsi { get; set; }
    public double StressRatio { get; set; }
    public double FatigueDamagePct { get; set; }
    public double ErosionDamagePct { get; set; }
    public string GoverningCriterion { get; set; } = "";
    public bool MeetsCriteria { get; set; }
    public List<string> Notes { get; set; } = new();
}

public class AcpaToolsInputs : INotifyPropertyChanged
{
    // 1. Evaporation Rate (ACI 305R / Menzel) — metric defaults tailored for hot weather (e.g. KSA)
    private double _airTempC = 38.0;                 // °C
    private double _concreteTempC = 32.0;            // °C
    private double _relativeHumidityPct = 25.0;      // %
    private double _windSpeedKmh = 18.0;             // km/h

    // 2. Composite k-Value (ACPA / AASHTO)
    private double _subgradeCbr = 8.0;               // %
    private double _subbaseThicknessMm = 150.0;      // mm
    private double _subbaseModulusPsi = 30000.0;     // psi (30k granular, 350k ATB, 700k CTB, 1.5M LCB)
    private string _subbasePreset = "Granular Base (E = 30,000 psi)";

    // 3. ACPA Quick ESAL Calculator
    private double _aadt = 12000;                    // vehicles/day (both directions)
    private double _percentTrucks = 12.0;            // %
    private double _directionalPct = 50.0;           // %
    private double _lanePct = 90.0;                  // %
    private int _designLifeYears = 20;
    private double _growthRatePct = 3.0;             // %
    private string _roadClass = "Minor Arterial (Flex TF=0.85 / Rigid TF=1.25)";

    public double AirTempC { get => _airTempC; set { _airTempC = value; OnPropertyChanged(); } }
    public double ConcreteTempC { get => _concreteTempC; set { _concreteTempC = value; OnPropertyChanged(); } }
    public double RelativeHumidityPct { get => _relativeHumidityPct; set { _relativeHumidityPct = value; OnPropertyChanged(); } }
    public double WindSpeedKmh { get => _windSpeedKmh; set { _windSpeedKmh = value; OnPropertyChanged(); } }

    public double SubgradeCbr { get => _subgradeCbr; set { _subgradeCbr = value; OnPropertyChanged(); } }
    public double SubbaseThicknessMm { get => _subbaseThicknessMm; set { _subbaseThicknessMm = value; OnPropertyChanged(); } }
    public double SubbaseModulusPsi { get => _subbaseModulusPsi; set { _subbaseModulusPsi = value; OnPropertyChanged(); } }
    public string SubbasePreset { get => _subbasePreset; set { _subbasePreset = value; OnPropertyChanged(); } }

    public double AADT { get => _aadt; set { _aadt = value; OnPropertyChanged(); } }
    public double PercentTrucks { get => _percentTrucks; set { _percentTrucks = value; OnPropertyChanged(); } }
    public double DirectionalPct { get => _directionalPct; set { _directionalPct = value; OnPropertyChanged(); } }
    public double LanePct { get => _lanePct; set { _lanePct = value; OnPropertyChanged(); } }
    public int DesignLifeYears { get => _designLifeYears; set { _designLifeYears = value; OnPropertyChanged(); } }
    public double GrowthRatePct { get => _growthRatePct; set { _growthRatePct = value; OnPropertyChanged(); } }
    public string RoadClass { get => _roadClass; set { _roadClass = value; OnPropertyChanged(); } }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class AcpaToolsResult
{
    // 1. Evaporation Rate
    public double EvaporationRateKgM2Hr { get; set; }
    public double EvaporationRateLbFt2Hr { get; set; }
    public string EvaporationRiskLevel { get; set; } = "";
    public string EvaporationRecommendation { get; set; } = "";

    // 2. Composite k-Value
    public double SubgradeMrPsi { get; set; }
    public double SubgradeKPci { get; set; }
    public double CompositeKPci { get; set; }
    public double CompositeKMpaPerM { get; set; }

    // 3. ACPA Quick ESAL
    public double AdttDesignLane { get; set; }
    public double FlexibleEsalMillions { get; set; }
    public double RigidEsalMillions { get; set; }

    public List<string> Notes { get; set; } = new();
}

public class OverlayInputs : INotifyPropertyChanged
{
    private double _existingAcMm = 120.0;
    private double _existingAcCoeff = 0.25;          // Fair condition (0.35 good, 0.25 fair, 0.15 poor)
    private double _existingBaseMm = 200.0;
    private double _existingBaseCoeff = 0.10;        // Fair/good granular base
    private double _existingSubbaseMm = 150.0;
    private double _existingSubbaseCoeff = 0.08;
    private double _millingDepthMm = 50.0;           // Mill & fill depth (mm)
    private double _subgradeCbr = 8.0;
    private double _reliability = 90.0;
    private double _standardDeviation = 0.45;
    private double _deltaPsi = 1.7;
    private double _newOverlayCoeff = 0.44;
    private string _conditionPreset = "Fair — Moderate Cracking (a1_eff = 0.25)";

    public double ExistingAcMm { get => _existingAcMm; set { _existingAcMm = value; OnPropertyChanged(); } }
    public double ExistingAcCoeff { get => _existingAcCoeff; set { _existingAcCoeff = value; OnPropertyChanged(); } }
    public double ExistingBaseMm { get => _existingBaseMm; set { _existingBaseMm = value; OnPropertyChanged(); } }
    public double ExistingBaseCoeff { get => _existingBaseCoeff; set { _existingBaseCoeff = value; OnPropertyChanged(); } }
    public double ExistingSubbaseMm { get => _existingSubbaseMm; set { _existingSubbaseMm = value; OnPropertyChanged(); } }
    public double ExistingSubbaseCoeff { get => _existingSubbaseCoeff; set { _existingSubbaseCoeff = value; OnPropertyChanged(); } }
    public double MillingDepthMm { get => _millingDepthMm; set { _millingDepthMm = value; OnPropertyChanged(); } }
    public double SubgradeCbr { get => _subgradeCbr; set { _subgradeCbr = value; OnPropertyChanged(); } }
    public double Reliability { get => _reliability; set { _reliability = value; OnPropertyChanged(); } }
    public double StandardDeviation { get => _standardDeviation; set { _standardDeviation = value; OnPropertyChanged(); } }
    public double DeltaPsi { get => _deltaPsi; set { _deltaPsi = value; OnPropertyChanged(); } }
    public double NewOverlayCoeff { get => _newOverlayCoeff; set { _newOverlayCoeff = value; OnPropertyChanged(); } }
    public string ConditionPreset { get => _conditionPreset; set { _conditionPreset = value; OnPropertyChanged(); } }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class OverlayResult
{
    public double FutureRequiredSN { get; set; }
    public double ExistingEffectiveSN { get; set; }
    public double OverlayRequiredSN { get; set; }
    public double MillingDepthMm { get; set; }
    public double RemainingExistingAcMm { get; set; }
    public double RequiredOverlayMm { get; set; }
    public double RequiredOverlayIn { get; set; }
    public double FinalProvidedSN { get; set; }
    public double StructuralAdequacyRatioPct { get; set; }
    public string StrategyRecommendation { get; set; } = "";
    public bool MeetsCriteria { get; set; }
    public List<string> Notes { get; set; } = new();
}

public enum RigidPavementType
{
    JPCP_JointedPlain,
    JRCP_JointedReinforced,
    CRCP_ContinuouslyReinforced,
    RCC_RollerCompacted
}

public class RigidTypesInputs : INotifyPropertyChanged
{
    private RigidPavementType _pavementType = RigidPavementType.JPCP_JointedPlain;
    private double _modulusRupturePsi = 650.0;       // Sc' (psi)
    private double _concreteModulusPsi = 4000000.0;  // Ec (psi)
    private double _compositeKPci = 200.0;           // Effective k (pci)
    private double _reliability = 90.0;              // %
    private double _standardDeviation = 0.35;        // So
    private double _deltaPsi = 2.0;                  // p0 - pt
    private double _drainageCoeff = 1.0;             // Cd
    private double _laneWidthM = 3.65;               // m (12 ft)
    private int _numberOfTiedLanes = 2;
    private double _jrcpJointSpacingM = 9.0;         // m (30 ft) for JRCP
    private double _subbaseFrictionFactor = 1.5;     // f (1.5 granular, 2.2 stabilized)
    private double _steelYieldMpa = 420.0;           // fy (MPa, Grade 60 = 420 MPa)
    private double _tempDropC = 25.0;                // Seasonal temperature drop ΔT (°C) for CRCP
    private double _shrinkageStrainMicro = 400.0;    // Drying shrinkage (microstrain) for CRCP

    public RigidPavementType PavementType { get => _pavementType; set { _pavementType = value; OnPropertyChanged(); } }
    public double ModulusRupturePsi { get => _modulusRupturePsi; set { _modulusRupturePsi = value; OnPropertyChanged(); } }
    public double ConcreteModulusPsi { get => _concreteModulusPsi; set { _concreteModulusPsi = value; OnPropertyChanged(); } }
    public double CompositeKPci { get => _compositeKPci; set { _compositeKPci = value; OnPropertyChanged(); } }
    public double Reliability { get => _reliability; set { _reliability = value; OnPropertyChanged(); } }
    public double StandardDeviation { get => _standardDeviation; set { _standardDeviation = value; OnPropertyChanged(); } }
    public double DeltaPsi { get => _deltaPsi; set { _deltaPsi = value; OnPropertyChanged(); } }
    public double DrainageCoeff { get => _drainageCoeff; set { _drainageCoeff = value; OnPropertyChanged(); } }
    public double LaneWidthM { get => _laneWidthM; set { _laneWidthM = value; OnPropertyChanged(); } }
    public int NumberOfTiedLanes { get => _numberOfTiedLanes; set { _numberOfTiedLanes = value; OnPropertyChanged(); } }
    public double JrcpJointSpacingM { get => _jrcpJointSpacingM; set { _jrcpJointSpacingM = value; OnPropertyChanged(); } }
    public double SubbaseFrictionFactor { get => _subbaseFrictionFactor; set { _subbaseFrictionFactor = value; OnPropertyChanged(); } }
    public double SteelYieldMpa { get => _steelYieldMpa; set { _steelYieldMpa = value; OnPropertyChanged(); } }
    public double TempDropC { get => _tempDropC; set { _tempDropC = value; OnPropertyChanged(); } }
    public double ShrinkageStrainMicro { get => _shrinkageStrainMicro; set { _shrinkageStrainMicro = value; OnPropertyChanged(); } }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class RigidTypesResult
{
    public RigidPavementType PavementType { get; set; }
    public string TypeDisplayName { get; set; } = "";
    public double LoadTransferJUsed { get; set; }
    public double SlabThicknessIn { get; set; }
    public double SlabThicknessMm { get; set; }
    public double JointSpacingM { get; set; }
    public double JointSpacingFt { get; set; }
    public double SteelRatioPercent { get; set; }            // ρ (%)
    public double LongitudinalSteelMm2PerM { get; set; }     // As (mm²/m)
    public string LongitudinalSteelSpec { get; set; } = "";
    public string TransverseOrTieSpec { get; set; } = "";
    public string DowelOrLiftSpec { get; set; } = "";
    public double CrcpCrackSpacingM { get; set; }
    public double CrcpCrackWidthMm { get; set; }
    public double CrcpSteelStressMpa { get; set; }
    public bool MeetsCriteria { get; set; }
    public List<string> Notes { get; set; } = new();
}

public enum AirportPavementType
{
    Flexible_P401,
    Rigid_P501
}

public class AirportFaaInputs : INotifyPropertyChanged
{
    private AirportPavementType _pavementType = AirportPavementType.Flexible_P401;
    private string _aircraftPreset = "B737-800 / A320 (Code C — 79 t, Dual Wheel D)";
    private double _grossWeightTons = 79.0;          // MTOW (metric tons)
    private int _wheelsPerMainGear = 2;              // 1=Single, 2=Dual, 4=Dual-Tandem, 6=Triple-Dual
    private double _tirePressurePsi = 205.0;         // psi
    private double _annualDepartures = 6000;         // departures/yr
    private int _designLifeYears = 20;               // FAA standard 20 years
    private double _subgradeCbr = 8.0;               // %
    private double _concreteFlexuralPsi = 650.0;     // P-501 R (psi)
    private double _concreteModulusPsi = 4000000.0;  // P-501 E (psi)

    public AirportPavementType PavementType { get => _pavementType; set { _pavementType = value; OnPropertyChanged(); } }
    public string AircraftPreset { get => _aircraftPreset; set { _aircraftPreset = value; OnPropertyChanged(); } }
    public double GrossWeightTons { get => _grossWeightTons; set { _grossWeightTons = value; OnPropertyChanged(); } }
    public int WheelsPerMainGear { get => _wheelsPerMainGear; set { _wheelsPerMainGear = value; OnPropertyChanged(); } }
    public double TirePressurePsi { get => _tirePressurePsi; set { _tirePressurePsi = value; OnPropertyChanged(); } }
    public double AnnualDepartures { get => _annualDepartures; set { _annualDepartures = value; OnPropertyChanged(); } }
    public int DesignLifeYears { get => _designLifeYears; set { _designLifeYears = value; OnPropertyChanged(); } }
    public double SubgradeCbr { get => _subgradeCbr; set { _subgradeCbr = value; OnPropertyChanged(); } }
    public double ConcreteFlexuralPsi { get => _concreteFlexuralPsi; set { _concreteFlexuralPsi = value; OnPropertyChanged(); } }
    public double ConcreteModulusPsi { get => _concreteModulusPsi; set { _concreteModulusPsi = value; OnPropertyChanged(); } }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class AirportFaaResult
{
    public AirportPavementType PavementType { get; set; }
    public string AircraftName { get; set; } = "";
    public double GrossWeightLbs { get; set; }
    public double SingleWheelLoadLbs { get; set; }
    public double SubgradeModulusPsi { get; set; }
    public double CumulativeDamageFactorCDF { get; set; }

    // Flexible (P-401 / P-403 / P-209 / P-154)
    public double SurfaceP401Mm { get; set; }
    public double StabilizedBaseP403Mm { get; set; }
    public double CrushedBaseP209Mm { get; set; }
    public double SubbaseP154Mm { get; set; }
    public double TotalFlexibleThicknessMm { get; set; }

    // Rigid (P-501 / P-306 / P-209)
    public double SlabP501Mm { get; set; }
    public double SlabP501In { get; set; }
    public double StabilizedSubbaseP306Mm { get; set; }
    public double RigidSubbaseP209Mm { get; set; }
    public double MaxJointSpacingM { get; set; }
    public string DowelSpec { get; set; } = "";

    public bool MeetsCriteria { get; set; }
    public List<string> Notes { get; set; } = new();
}

public class PavementProject
{
    public string ProjectName { get; set; } = "New Pavement Design";
    public string Location { get; set; } = "Riyadh, KSA";
    public string Region { get; set; } = "Central (Riyadh) — PG 76-10";
    public string ApprovingAuthority { get; set; } = "Roads General Authority (RGA)";
    public string Designer { get; set; } = "";
    public string Reviewer { get; set; } = "";
    public string DocumentNo { get; set; } = "PVD-SHC308-001";
    public DateTime DateCreated { get; set; } = DateTime.Today;
    public DesignMethod Method { get; set; } = DesignMethod.Shc308;

    public TrafficData Traffic { get; set; } = new();
    public FlexibleInputs Flexible { get; set; } = new();
    public RigidInputs Rigid { get; set; } = new();
    public PcaRigidInputs PcaRigid { get; set; } = new();
    public MepdgLiteInputs MepdgLite { get; set; } = new();
    public LccaInputs Lcca { get; set; } = new();
    public Shc308Inputs Shc308 { get; set; } = new();
    public AxleLoadInputs AxleLoad { get; set; } = new();
    public GeogridInputs Geogrid { get; set; } = new();
    public PavementDesignerInputs PaveDesigner { get; set; } = new();
    public AcpaToolsInputs AcpaTools { get; set; } = new();
    public OverlayInputs Overlay { get; set; } = new();
    public RigidTypesInputs RigidTypes { get; set; } = new();
    public AirportFaaInputs AirportFaa { get; set; } = new();

    public FlexibleResult? FlexibleResult { get; set; }
    public RigidResult? RigidResult { get; set; }
    public PcaRigidResult? PcaRigidResult { get; set; }
    public MepdgLiteResult? MepdgLiteResult { get; set; }
    public LccaResult? LccaResult { get; set; }
    public Shc308Result? Shc308Result { get; set; }
    public AxleLoadResult? AxleLoadResult { get; set; }
    public GeogridResult? GeogridResult { get; set; }
    public PavementDesignerResult? PaveDesignerResult { get; set; }
    public AcpaToolsResult? AcpaToolsResult { get; set; }
    public OverlayResult? OverlayResult { get; set; }
    public RigidTypesResult? RigidTypesResult { get; set; }
    public AirportFaaResult? AirportFaaResult { get; set; }
}
