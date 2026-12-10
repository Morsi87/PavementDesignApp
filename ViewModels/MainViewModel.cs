using System.ComponentModel;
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
    Results
}

public class MainViewModel : INotifyPropertyChanged
{
    private PavementProject _project = new();
    private string _statusMessage = "Ready — configure inputs and click Compute Design.";
    private ActiveSection _activeSection = ActiveSection.Flexible;

    public SnackbarMessageQueue SnackbarMessageQueue { get; } = new(TimeSpan.FromSeconds(3));

    public MainViewModel()
    {
        NewCommand = new RelayCommand(NewProject);
        OpenCommand = new RelayCommand(OpenProjectDialog);
        SaveCommand = new RelayCommand(SaveProjectDialog);
        OpenTrafficCommand = new RelayCommand(OpenTrafficEditor);
        ComputeCommand = new RelayCommand(RunDesign);
        ShowResultsCommand = new RelayCommand(() => ActiveSection = ActiveSection.Results);
    }

    public ICommand NewCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand SaveCommand { get; }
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
            OnPropertyChanged();
            RefreshNavigation();
        }
    }

    public bool IsFlexible
    {
        get => ActiveSection == ActiveSection.Flexible;
        set
        {
            if (value) ActiveSection = ActiveSection.Flexible;
        }
    }

    public bool IsRigid
    {
        get => ActiveSection == ActiveSection.Rigid;
        set
        {
            if (value) ActiveSection = ActiveSection.Rigid;
        }
    }

    public bool IsResults
    {
        get => ActiveSection == ActiveSection.Results;
        set
        {
            if (value) ActiveSection = ActiveSection.Results;
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public FlexibleResult? FlexResult => Project.FlexibleResult;
    public RigidResult? RigidResult => Project.RigidResult;
    public bool HasNoResults => FlexResult == null && RigidResult == null;

    public void RunFlexibleDesign()
    {
        Project.Method = DesignMethod.Flexible;
        Project.FlexibleResult = Aashto93.DesignFlexible(Project.Flexible, Project.Traffic);
        Project.RigidResult = null;
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"Flexible design complete — SN required {Project.FlexibleResult.RequiredSN:F2}, provided {Project.FlexibleResult.SNProvided:F2} (AC {Project.FlexibleResult.ACThickness:F1}\" / Base {Project.FlexibleResult.BaseThickness:F1}\" / Subbase {Project.FlexibleResult.SubbaseThickness:F1}\").";
        SnackbarMessageQueue.Enqueue("Flexible pavement design computed.");
    }

    public void RunRigidDesign()
    {
        Project.Method = DesignMethod.Rigid;
        Project.RigidResult = Aashto93.DesignRigid(Project.Rigid, Project.Traffic);
        Project.FlexibleResult = null;
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"Rigid design complete — slab thickness D = {Project.RigidResult.SlabThickness:F1} in (k = {Project.RigidResult.KEffective:N0} pci).";
        SnackbarMessageQueue.Enqueue("Rigid pavement design computed.");
    }

    public void RunDesign()
    {
        if (Project.Method == DesignMethod.Flexible) RunFlexibleDesign();
        else RunRigidDesign();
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
        if (dialog.ShowDialog() == true)
        {
            if (SaveProject(dialog.FileName))
                SnackbarMessageQueue.Enqueue("Project saved.");
        }
    }

    private void OpenProjectDialog()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open Pavement Design Project",
            Filter = "Pavement Project (*.json)|*.json|All Files (*.*)|*.*"
        };
        if (dialog.ShowDialog() == true)
        {
            if (LoadProject(dialog.FileName))
                SnackbarMessageQueue.Enqueue("Project loaded.");
        }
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
            ActiveSection = Project.Method == DesignMethod.Rigid ? ActiveSection.Rigid : ActiveSection.Flexible;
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
        OnPropertyChanged(nameof(IsResults));
    }

    private void RefreshResults()
    {
        OnPropertyChanged(nameof(FlexResult));
        OnPropertyChanged(nameof(RigidResult));
        OnPropertyChanged(nameof(HasNoResults));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
