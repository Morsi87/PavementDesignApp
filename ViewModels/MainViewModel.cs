using System.ComponentModel;
using System.Runtime.CompilerServices;
using PavementDesignApp.Engine;
using PavementDesignApp.Models;
using PavementDesignApp.Services;

namespace PavementDesignApp.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private PavementProject _project = new();
    private string _statusMessage = "Ready";

    public PavementProject Project
    {
        get => _project;
        set { _project = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsFlexible)); OnPropertyChanged(nameof(IsRigid)); }
    }

    public bool IsFlexible => Project.Method == DesignMethod.Flexible;
    public bool IsRigid => Project.Method == DesignMethod.Rigid;

    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public FlexibleResult? FlexResult => Project.FlexibleResult;
    public RigidResult? RigidResult => Project.RigidResult;

    public void RunFlexibleDesign()
    {
        Project.Method = DesignMethod.Flexible;
        Project.FlexibleResult = Aashto93.DesignFlexible(Project.Flexible, Project.Traffic);
        Project.RigidResult = null;
        RefreshResults();
        StatusMessage = $"Flexible design complete — SN required {Project.FlexibleResult!.RequiredSN:F2}, provided {Project.FlexibleResult.SNProvided:F2}.";
    }

    public void RunRigidDesign()
    {
        Project.Method = DesignMethod.Rigid;
        Project.RigidResult = Aashto93.DesignRigid(Project.Rigid, Project.Traffic);
        Project.FlexibleResult = null;
        RefreshResults();
        StatusMessage = $"Rigid design complete — slab thickness {Project.RigidResult!.SlabThickness:F1} in.";
    }

    public void RunDesign()
    {
        if (IsFlexible) RunFlexibleDesign(); else RunRigidDesign();
    }

    public bool SaveProject(string path)
    {
        try { ProjectStorage.Save(Project, path); StatusMessage = $"Saved to {path}"; return true; }
        catch (Exception ex) { StatusMessage = $"Save failed: {ex.Message}"; return false; }
    }

    public bool LoadProject(string path)
    {
        try
        {
            Project = ProjectStorage.Load(path);
            StatusMessage = $"Loaded {path}";
            return true;
        }
        catch (Exception ex) { StatusMessage = $"Load failed: {ex.Message}"; return false; }
    }

    public void NewProject()
    {
        Project = new PavementProject();
        StatusMessage = "New project created.";
    }

    private void RefreshResults()
    {
        OnPropertyChanged(nameof(FlexResult));
        OnPropertyChanged(nameof(RigidResult));
        OnPropertyChanged(nameof(IsFlexible));
        OnPropertyChanged(nameof(IsRigid));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
