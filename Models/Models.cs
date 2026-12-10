namespace PavementDesignApp.Models;

public enum DesignMethod
{
    Flexible,
    Rigid
}

public class TrafficData
{
    public double AnnualTruckVolume { get; set; } = 5000;      // trucks/year (both directions)
    public double DirectionalDistribution { get; set; } = 50;  // % in design lane direction
    public double LaneDistribution { get; set; } = 100;        // % in design lane
    public int DesignPeriodYears { get; set; } = 20;
    public double GrowthRate { get; set; } = 2.0;               // % annual growth
    public double TruckFactor { get; set; } = 0.8;              // ESAL per truck
    public double DesignESAL { get; set; }                     // computed, in millions (W18)

    public void ComputeESAL()
    {
        double n = AnnualTruckVolume * DesignPeriodYears;
        double g = GrowthRate / 100.0;
        double growthFactor = g > 0 ? ((Math.Pow(1 + g, DesignPeriodYears) - 1) / g) : DesignPeriodYears;
        DesignESAL = (AnnualTruckVolume * growthFactor
                      * DirectionalDistribution / 100.0
                      * LaneDistribution / 100.0
                      * TruckFactor) / 1e6;
    }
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
    public double SN1 { get; set; }  // over AC (required)
    public double SN2 { get; set; }  // over base (required)
    public double SN3 { get; set; }  // over subbase/subgrade (required)
    public double ACThickness { get; set; }       // inches
    public double BaseThickness { get; set; }     // inches (provided)
    public double SubbaseThickness { get; set; }  // inches (provided)
    public double SNProvided { get; set; }
    public double PredictedESAL { get; set; }     // millions
    public bool MeetsCriteria { get; set; }
    public List<string> Notes { get; set; } = new();
}

public class RigidResult
{
    public double SlabThickness { get; set; }     // inches (D)
    public double DeltaPSI { get; set; }
    public double Zr { get; set; }
    public double PredictedESAL { get; set; }     // millions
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
