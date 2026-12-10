using System.ComponentModel;

namespace PavementDesignApp.Services;

public class UnitSystemService : INotifyPropertyChanged
{
    public static UnitSystemService Instance { get; } = new();

    private bool _isMetric = true;

    public bool IsMetric
    {
        get => _isMetric;
        set
        {
            if (_isMetric == value) return;
            _isMetric = value;
            OnPropertyChanged(nameof(IsMetric));
            OnPropertyChanged(nameof(IsImperial));
            OnPropertyChanged(nameof(UnitToggleLabel));
            OnPropertyChanged(nameof(SystemDisplayName));
            OnPropertyChanged("Item[]");
        }
    }

    public bool IsImperial => !IsMetric;

    public string UnitToggleLabel => IsMetric ? "SI (Metric)" : "US (Imperial)";
    public string SystemDisplayName => IsMetric ? "Metric (SI: mm, MPa, kN, °C)" : "Imperial (US: in, psi, kip, °F)";

    public void ToggleUnits() => IsMetric = !IsMetric;

    public string this[string key]
    {
        get => GetUnitLabel(key);
        set { /* no-op for WPF TwoWay defaults */ }
    }

    public string GetUnitLabel(string key) => (key, IsMetric) switch
    {
        ("Len", true) => "mm",
        ("Len", false) => "in",
        ("LenLarge", true) => "m",
        ("LenLarge", false) => "ft",
        ("Modulus", true) => "MPa",
        ("Modulus", false) => "psi",
        ("SubgradeK", true) => "MPa/m",
        ("SubgradeK", false) => "pci",
        ("Force", true) => "kN",
        ("Force", false) => "kip",
        ("Pressure", true) => "kPa",
        ("Pressure", false) => "psi",
        ("Temp", true) => "°C",
        ("Temp", false) => "°F",
        ("Speed", true) => "km/h",
        ("Speed", false) => "mph",
        ("Evap", true) => "kg/m²·h",
        ("Evap", false) => "lb/ft²·h",
        _ => key
    };

    // ===== Conversion Helpers =====
    public static double InToMm(double inches) => inches * 25.4;
    public static double MmToIn(double mm) => mm / 25.4;
    public static double PsiToMpa(double psi) => psi * 0.00689476;
    public static double MpaToPsi(double mpa) => mpa / 0.00689476;
    public static double PciToMpaM(double pci) => pci * 0.271447;
    public static double MpaMToPci(double mpam) => mpam / 0.271447;
    public static double KipToKn(double kip) => kip * 4.44822;
    public static double KnToKip(double kn) => kn / 4.44822;
    public static double CToF(double c) => c * 9.0 / 5.0 + 32.0;

    // ===== Formatting Helpers (Primary Active Unit + Dual Reference) =====
    public string FormatLenFromMm(double mm)
        => IsMetric ? $"{mm:F0} mm ({MmToIn(mm):F1} in)" : $"{MmToIn(mm):F1} in ({mm:F0} mm)";

    public string FormatLenShortFromMm(double mm)
        => IsMetric ? $"{mm:F0} mm" : $"{MmToIn(mm):F1} in";

    public string FormatLenFromIn(double inches)
        => IsMetric ? $"{InToMm(inches):F0} mm ({inches:F1} in)" : $"{inches:F1} in ({InToMm(inches):F0} mm)";

    public string FormatLenShortFromIn(double inches)
        => IsMetric ? $"{InToMm(inches):F0} mm" : $"{inches:F1} in";

    public string FormatModulusFromPsi(double psi)
        => IsMetric ? $"{PsiToMpa(psi):F1} MPa" : $"{psi:N0} psi";

    public string FormatKFromPci(double pci)
        => IsMetric ? $"{PciToMpaM(pci):F1} MPa/m" : $"{pci:N0} pci";

    public string FormatEvapFromKg(double kgM2Hr)
        => IsMetric ? $"{kgM2Hr:F2} kg/m²·h" : $"{kgM2Hr * 0.204816:F3} lb/ft²·h";

    public string FormatJointFromM(double meters)
        => IsMetric ? $"{meters:F2} m" : $"{meters / 0.3048:F1} ft";

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string name)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
