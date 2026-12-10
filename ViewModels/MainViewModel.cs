using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using PavementDesignApp.Engine;
using PavementDesignApp.Models;
using PavementDesignApp.Services;
using PavementDesignApp.Views;

namespace PavementDesignApp.ViewModels;

public enum ActiveSection
{
    Flexible,
    Rigid,
    PcaRigid,
    MepdgLite,
    Lcca,
    Charts,
    Results
}

public class MainViewModel : INotifyPropertyChanged
{
    private PavementProject _project = new();
    private string _statusMessage = "Ready — choose a design module, configure inputs, and click Compute Design.";
    private ActiveSection _activeSection = ActiveSection.Flexible;

    public SnackbarMessageQueue SnackbarMessageQueue { get; } = new(TimeSpan.FromSeconds(3));

    public MainViewModel()
    {
        NewCommand = new RelayCommand(NewProject);
        OpenCommand = new RelayCommand(OpenProjectDialog);
        SaveCommand = new RelayCommand(SaveProjectDialog);
        ExportPdfCommand = new RelayCommand(ExportPdfDialog);
        ExportHtmlCommand = new RelayCommand(ExportHtmlDialog);
        OpenTrafficCommand = new RelayCommand(OpenTrafficEditor);
        ComputeCommand = new RelayCommand(RunActiveCalculation);
        ShowResultsCommand = new RelayCommand(() => ActiveSection = ActiveSection.Results);
    }

    public ICommand NewCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand ExportPdfCommand { get; }
    public ICommand ExportHtmlCommand { get; }
    public ICommand OpenTrafficCommand { get; }
    public ICommand ComputeCommand { get; }
    public ICommand ShowResultsCommand { get; }

    public PavementProject Project
    {
        get => _project;
        set
        {
            _project = value;
            _project.Traffic.ComputeESAL();
            OnPropertyChanged();
            RefreshNavigation();
            RefreshResults();
        }
    }

    public ActiveSection ActiveSection
    {
        get => _activeSection;
        set
        {
            if (_activeSection == value) return;
            _activeSection = value;
            if (value == ActiveSection.Flexible) Project.Method = DesignMethod.Flexible;
            else if (value == ActiveSection.Rigid) Project.Method = DesignMethod.Rigid;
            else if (value == ActiveSection.PcaRigid) Project.Method = DesignMethod.PcaRigid;
            else if (value == ActiveSection.MepdgLite) Project.Method = DesignMethod.MepdgLite;
            OnPropertyChanged();
            RefreshNavigation();
        }
    }

    public bool IsFlexible { get => ActiveSection == ActiveSection.Flexible; set { if (value) ActiveSection = ActiveSection.Flexible; } }
    public bool IsRigid { get => ActiveSection == ActiveSection.Rigid; set { if (value) ActiveSection = ActiveSection.Rigid; } }
    public bool IsPcaRigid { get => ActiveSection == ActiveSection.PcaRigid; set { if (value) ActiveSection = ActiveSection.PcaRigid; } }
    public bool IsMepdgLite { get => ActiveSection == ActiveSection.MepdgLite; set { if (value) ActiveSection = ActiveSection.MepdgLite; } }
    public bool IsLcca { get => ActiveSection == ActiveSection.Lcca; set { if (value) ActiveSection = ActiveSection.Lcca; } }
    public bool IsCharts { get => ActiveSection == ActiveSection.Charts; set { if (value) ActiveSection = ActiveSection.Charts; } }
    public bool IsResults { get => ActiveSection == ActiveSection.Results; set { if (value) ActiveSection = ActiveSection.Results; } }

    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public FlexibleResult? FlexResult => Project.FlexibleResult;
    public RigidResult? RigidResult => Project.RigidResult;
    public PcaRigidResult? PcaResult => Project.PcaRigidResult;
    public MepdgLiteResult? MepdgResult => Project.MepdgLiteResult;
    public LccaResult? LccaResult => Project.LccaResult;

    public bool HasNoResults => FlexResult == null && RigidResult == null && PcaResult == null && MepdgResult == null && LccaResult == null;

    public void RunFlexibleDesign()
    {
        Project.Method = DesignMethod.Flexible;
        Project.FlexibleResult = Aashto93.DesignFlexible(Project.Flexible, Project.Traffic);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"AASHTO 93 Flexible complete — SN req {Project.FlexibleResult.RequiredSN:F2}, prov {Project.FlexibleResult.SNProvided:F2} (AC {Project.FlexibleResult.ACThickness:F1}\" / Base {Project.FlexibleResult.BaseThickness:F1}\" / Subbase {Project.FlexibleResult.SubbaseThickness:F1}\").";
        SnackbarMessageQueue.Enqueue("AASHTO 93 Flexible design computed.");
    }

    public void RunRigidDesign()
    {
        Project.Method = DesignMethod.Rigid;
        Project.RigidResult = Aashto93.DesignRigid(Project.Rigid, Project.Traffic);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"AASHTO 93 Rigid complete — slab thickness D = {Project.RigidResult.SlabThickness:F1} in (k = {Project.RigidResult.KEffective:N0} pci).";
        SnackbarMessageQueue.Enqueue("AASHTO 93 Rigid design computed.");
    }

    public void RunPcaRigidDesign()
    {
        Project.Method = DesignMethod.PcaRigid;
        Project.PcaRigidResult = PcaRigidEngine.Design(Project.PcaRigid);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"PCA Rigid complete — D = {Project.PcaRigidResult.SlabThickness:F1} in (Fatigue {Project.PcaRigidResult.FatigueDamagePercent:F1}%, Erosion {Project.PcaRigidResult.ErosionDamagePercent:F1}%, {Project.PcaRigidResult.GoverningCriterion}).";
        SnackbarMessageQueue.Enqueue("PCA / StreetPave Rigid design computed.");
    }

    public void RunMepdgLiteAnalysis()
    {
        Project.Method = DesignMethod.MepdgLite;
        Project.MepdgLiteResult = MepdgLiteEngine.Analyze(Project.MepdgLite, Project.Traffic);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"MEPDG Lite complete — εt = {Project.MepdgLiteResult.TensileStrainMicro:F1} με, εc = {Project.MepdgLiteResult.CompressiveStrainMicro:F1} με ({Project.MepdgLiteResult.GoverningMode}).";
        SnackbarMessageQueue.Enqueue("MEPDG Lite layered elastic analysis computed.");
    }

    public void RunLccaAnalysis()
    {
        Project.LccaResult = LccaEngine.Evaluate(Project);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"LCCA complete — {Project.LccaResult.RecommendedAlternative} has lowest NPV (saves ${Project.LccaResult.NpvSavings:N0}).";
        SnackbarMessageQueue.Enqueue("LCCA life-cycle cost evaluation computed.");
    }

    public void RunActiveCalculation()
    {
        switch (ActiveSection)
        {
            case ActiveSection.Flexible:
                RunFlexibleDesign();
                break;
            case ActiveSection.Rigid:
                RunRigidDesign();
                break;
            case ActiveSection.PcaRigid:
                RunPcaRigidDesign();
                break;
            case ActiveSection.MepdgLite:
                RunMepdgLiteAnalysis();
                break;
            case ActiveSection.Lcca:
                RunLccaAnalysis();
                break;
            default:
                // From Charts or Results, recompute the active DesignMethod
                switch (Project.Method)
                {
                    case DesignMethod.Rigid: RunRigidDesign(); break;
                    case DesignMethod.PcaRigid: RunPcaRigidDesign(); break;
                    case DesignMethod.MepdgLite: RunMepdgLiteAnalysis(); break;
                    default: RunFlexibleDesign(); break;
                }
                break;
        }
    }

    private async void OpenTrafficEditor()
    {
        try
        {
            var editor = new TrafficEditorView { DataContext = Project.Traffic };
            await DialogHost.Show(editor, "RootDialog");
            Project.Traffic.ComputeESAL();
            StatusMessage = $"Traffic updated — Design ESAL (W18) = {Project.Traffic.DesignESAL:F3} M.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Could not open traffic editor: {ex.Message}";
        }
    }

    private void SaveProjectDialog()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save Pavement Design Project",
            Filter = "Pavement Project (*.json)|*.json|All Files (*.*)|*.*",
            DefaultExt = ".json",
            FileName = "pavement-design.json"
        };
        if (dialog.ShowDialog() == true && SaveProject(dialog.FileName))
            SnackbarMessageQueue.Enqueue("Project saved.");
    }

    private void OpenProjectDialog()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open Pavement Design Project",
            Filter = "Pavement Project (*.json)|*.json|All Files (*.*)|*.*"
        };
        if (dialog.ShowDialog() == true && LoadProject(dialog.FileName))
            SnackbarMessageQueue.Enqueue("Project loaded.");
    }

    private void ExportPdfDialog()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export Engineering Report (PDF)",
            Filter = "PDF Document (*.pdf)|*.pdf",
            DefaultExt = ".pdf",
            FileName = "PavementDesignReport.pdf"
        };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                ReportExporter.ExportPdf(Project, dialog.FileName);
                StatusMessage = $"PDF report exported to {dialog.FileName}";
                SnackbarMessageQueue.Enqueue("PDF report exported.");
                TryOpenFile(dialog.FileName);
            }
            catch (Exception ex)
            {
                StatusMessage = $"PDF export failed: {ex.Message}";
            }
        }
    }

    private void ExportHtmlDialog()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export Engineering Report (HTML)",
            Filter = "HTML Report (*.html)|*.html",
            DefaultExt = ".html",
            FileName = "PavementDesignReport.html"
        };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                ReportExporter.ExportHtml(Project, dialog.FileName);
                StatusMessage = $"HTML report exported to {dialog.FileName}";
                SnackbarMessageQueue.Enqueue("HTML report exported.");
                TryOpenFile(dialog.FileName);
            }
            catch (Exception ex)
            {
                StatusMessage = $"HTML export failed: {ex.Message}";
            }
        }
    }

    private static void TryOpenFile(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch { /* ignore if no viewer associated */ }
    }

    public bool SaveProject(string path)
    {
        try
        {
            ProjectStorage.Save(Project, path);
            StatusMessage = $"Saved to {path}";
            return true;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Save failed: {ex.Message}";
            return false;
        }
    }

    public bool LoadProject(string path)
    {
        try
        {
            Project = ProjectStorage.Load(path);
            ActiveSection = Project.Method switch
            {
                DesignMethod.Rigid => ActiveSection.Rigid,
                DesignMethod.PcaRigid => ActiveSection.PcaRigid,
                DesignMethod.MepdgLite => ActiveSection.MepdgLite,
                _ => ActiveSection.Flexible
            };
            StatusMessage = $"Loaded {path}";
            return true;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Load failed: {ex.Message}";
            return false;
        }
    }

    public void NewProject()
    {
        Project = new PavementProject();
        ActiveSection = ActiveSection.Flexible;
        StatusMessage = "New project created.";
        SnackbarMessageQueue.Enqueue("New project created.");
    }

    private void RefreshNavigation()
    {
        OnPropertyChanged(nameof(IsFlexible));
        OnPropertyChanged(nameof(IsRigid));
        OnPropertyChanged(nameof(IsPcaRigid));
        OnPropertyChanged(nameof(IsMepdgLite));
        OnPropertyChanged(nameof(IsLcca));
        OnPropertyChanged(nameof(IsCharts));
        OnPropertyChanged(nameof(IsResults));
    }

    private void RefreshResults()
    {
        OnPropertyChanged(nameof(FlexResult));
        OnPropertyChanged(nameof(RigidResult));
        OnPropertyChanged(nameof(PcaResult));
        OnPropertyChanged(nameof(MepdgResult));
        OnPropertyChanged(nameof(LccaResult));
        OnPropertyChanged(nameof(HasNoResults));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
