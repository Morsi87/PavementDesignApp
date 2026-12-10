using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PavementDesignApp.Models;

public enum DesignMethod
{
    Flexible,
    Rigid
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
    // Subgrade
    public double SubgradeCBR { get; set; } = 8.0;
    public double ResilientModulus { get; set; } = 12000; // psi (computed from CBR if 0)

    // Reliability / serviceability
    public double Reliability { get; set; } = 90;          // %
    public double StandardDeviation { get; set; } = 0.45;  // So
    public double InitialServiceability { get; set; } = 4.2;
    public double TerminalServiceability { get; set; } = 2.5;

    // Layer coefficients & drainage
    public double ACoeff { get; set; } = 0.44;          // asphalt concrete
    public double BaseCoeff { get; set; } = 0.14;       // granular base
    public double SubbaseCoeff { get; set; } = 0.11;    // granular subbase
    public double BaseDrainage { get; set; } = 1.0;     // m2
    public double SubbaseDrainage { get; set; } = 1.0;  // m3
}

public class RigidInputs
{
    // Concrete
    public double ModulusRupture { get; set; } = 650;       // psi (Sc')
    public double ConcreteModulus { get; set; } = 4000000;  // psi (Ec)
    public double PoissonRatio { get; set; } = 0.15;

    // Foundation
    public double CompositeK { get; set; } = 200;           // pci (k)
    public double SubbaseK { get; set; } = 0;               // pci, 0 = use subgrade only
    public double SubgradeK { get; set; } = 0;              // pci

    // Loads / joints
    public double LoadSafetyFactor { get; set; } = 1.1;     // Jsf
    public double LoadTransferCoeff { get; set; } = 3.2;    // J
    public double DrainageCoeff { get; set; } = 1.0;        // Cd

    // Reliability / serviceability
    public double Reliability { get; set; } = 90;           // %
    public double StandardDeviation { get; set; } = 0.35;   // So
    public double InitialServiceability { get; set; } = 4.5;
    public double TerminalServiceability { get; set; } = 2.5;
}

public class FlexibleResult
{
    public double RequiredSN { get; set; }
    public double ResilientModulusUsed { get; set; }
    public double Zr { get; set; }
    public double DeltaPSI { get; set; }
    public double SN1 { get; set; }  // over base (required)
    public double SN2 { get; set; }  // over subbase (required)
    public double SN3 { get; set; }  // over subgrade (required)
    public double ACThickness { get; set; }       // inches
    public double BaseThickness { get; set; }     // inches (provided)
    public double SubbaseThickness { get; set; }  // inches (provided)
    public double ACoeffUsed { get; set; }
    public double BaseEffectiveCoeff { get; set; }
    public double SubbaseEffectiveCoeff { get; set; }
    public double SNProvided { get; set; }
    public double DesignESAL { get; set; }        // millions (input W18)
    public double PredictedESAL { get; set; }     // millions (capacity)
    public bool MeetsCriteria { get; set; }
    public List<string> Notes { get; set; } = new();
}

public class RigidResult
{
    public double SlabThickness { get; set; }     // inches (D)
    public double DeltaPSI { get; set; }
    public double Zr { get; set; }
    public double DesignESAL { get; set; }        // millions (input W18 * Jsf)
    public double PredictedESAL { get; set; }     // millions (capacity)
    public double KEffective { get; set; }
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
    public FlexibleResult? FlexibleResult { get; set; }
    public RigidResult? RigidResult { get; set; }
}
