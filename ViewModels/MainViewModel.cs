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
    Shc308,
    Overlay,
    AxleLoad,
    Geogrid,
    PaveDesigner,
    AcpaTools,
    Flexible,
    Rigid,
    RigidTypes,
    Airport,
    PcaRigid,
    MepdgLite,
    Lcca,
    Charts,
    Results
}

public class MainViewModel : INotifyPropertyChanged
{
    private PavementProject _project = new();
    private string _statusMessage = LocalizationService.Instance["StatusReady"];
    private ActiveSection _activeSection = ActiveSection.Shc308;

    public LocalizationService Loc => LocalizationService.Instance;
    public UnitSystemService Units => UnitSystemService.Instance;
    public SnackbarMessageQueue SnackbarMessageQueue { get; } = new(TimeSpan.FromSeconds(3));

    public MainViewModel()
    {
        NewCommand = new RelayCommand(NewProject);
        OpenCommand = new RelayCommand(OpenProjectDialog);
        SaveCommand = new RelayCommand(SaveProjectDialog);
        OpenProjectInfoCommand = new RelayCommand(OpenProjectInfoDialog);
        ExportPdfCommand = new RelayCommand(ExportPdfDialog);
        ExportHtmlCommand = new RelayCommand(ExportHtmlDialog);
        ToggleLanguageCommand = new RelayCommand(ToggleLanguage);
        ToggleUnitsCommand = new RelayCommand(ToggleUnits);
        OpenTrafficCommand = new RelayCommand(OpenTrafficEditor);
        ComputeCommand = new RelayCommand(RunActiveCalculation);
        ShowResultsCommand = new RelayCommand(() => ActiveSection = ActiveSection.Results);
    }

    public ICommand NewCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand OpenProjectInfoCommand { get; }
    public ICommand ExportPdfCommand { get; }
    public ICommand ExportHtmlCommand { get; }
    public ICommand ToggleLanguageCommand { get; }
    public ICommand ToggleUnitsCommand { get; }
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
            if (value == ActiveSection.Shc308) Project.Method = DesignMethod.Shc308;
            else if (value == ActiveSection.Flexible) Project.Method = DesignMethod.Flexible;
            else if (value == ActiveSection.Rigid) Project.Method = DesignMethod.Rigid;
            else if (value == ActiveSection.PcaRigid) Project.Method = DesignMethod.PcaRigid;
            else if (value == ActiveSection.MepdgLite) Project.Method = DesignMethod.MepdgLite;
            OnPropertyChanged();
            RefreshNavigation();
        }
    }

    public bool IsShc308 { get => ActiveSection == ActiveSection.Shc308; set { if (value) ActiveSection = ActiveSection.Shc308; } }
    public bool IsOverlay { get => ActiveSection == ActiveSection.Overlay; set { if (value) ActiveSection = ActiveSection.Overlay; } }
    public bool IsAxleLoad { get => ActiveSection == ActiveSection.AxleLoad; set { if (value) ActiveSection = ActiveSection.AxleLoad; } }
    public bool IsGeogrid { get => ActiveSection == ActiveSection.Geogrid; set { if (value) ActiveSection = ActiveSection.Geogrid; } }
    public bool IsPaveDesigner { get => ActiveSection == ActiveSection.PaveDesigner; set { if (value) ActiveSection = ActiveSection.PaveDesigner; } }
    public bool IsAcpaTools { get => ActiveSection == ActiveSection.AcpaTools; set { if (value) ActiveSection = ActiveSection.AcpaTools; } }
    public bool IsFlexible { get => ActiveSection == ActiveSection.Flexible; set { if (value) ActiveSection = ActiveSection.Flexible; } }
    public bool IsRigid { get => ActiveSection == ActiveSection.Rigid; set { if (value) ActiveSection = ActiveSection.Rigid; } }
    public bool IsRigidTypes { get => ActiveSection == ActiveSection.RigidTypes; set { if (value) ActiveSection = ActiveSection.RigidTypes; } }
    public bool IsAirport { get => ActiveSection == ActiveSection.Airport; set { if (value) ActiveSection = ActiveSection.Airport; } }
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

    public Shc308Result? ShcResult => Project.Shc308Result;
    public OverlayResult? OverlayResult => Project.OverlayResult;
    public AxleLoadResult? AxleResult => Project.AxleLoadResult;
    public GeogridResult? GeogridResult => Project.GeogridResult;
    public PavementDesignerResult? PaveDesignerResult => Project.PaveDesignerResult;
    public AcpaToolsResult? AcpaToolsResult => Project.AcpaToolsResult;
    public FlexibleResult? FlexResult => Project.FlexibleResult;
    public RigidResult? RigidResult => Project.RigidResult;
    public RigidTypesResult? RigidTypesResult => Project.RigidTypesResult;
    public AirportFaaResult? AirportFaaResult => Project.AirportFaaResult;
    public PcaRigidResult? PcaResult => Project.PcaRigidResult;
    public MepdgLiteResult? MepdgResult => Project.MepdgLiteResult;
    public LccaResult? LccaResult => Project.LccaResult;

    public bool HasNoResults => ShcResult == null && OverlayResult == null && AxleResult == null && GeogridResult == null && PaveDesignerResult == null && AcpaToolsResult == null && FlexResult == null && RigidResult == null && RigidTypesResult == null && AirportFaaResult == null && PcaResult == null && MepdgResult == null && LccaResult == null;

    private void ToggleLanguage()
    {
        Loc.ToggleLanguage();
        StatusMessage = Loc.IsArabic ? "تم التحويل إلى اللغة العربية (RTL)." : "Switched to English (LTR).";
    }

    private void ToggleUnits()
    {
        Units.ToggleUnits();
        StatusMessage = Loc.IsArabic
            ? (Units.IsMetric ? "تم التحويل إلى النظام المتري (SI: mm, MPa, kN, °C)." : "تم التحويل إلى النظام الإمبراطوري (US: in, psi, kip, °F).")
            : $"Switched display units to {Units.SystemDisplayName}.";
        SnackbarMessageQueue.Enqueue(Units.UnitToggleLabel);
    }

    public void RunShc308Design()
    {
        Project.Method = DesignMethod.Shc308;
        Project.Shc308Result = Shc308Engine.Design(Project.Shc308, Project.Traffic);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        var s = Project.Shc308Result;
        StatusMessage = Loc.IsArabic
            ? $"تم تصميم SHC 308 — أسفلت {s.TotalAcMm:F0} مم | أساس {s.GranularBaseMm:F0} مم | ما تحت الأساس {s.SubbaseMm:F0} مم ({s.RecommendedBinderPG})."
            : $"SHC 308 complete — AC {s.TotalAcMm:F0} mm | Base {s.GranularBaseMm:F0} mm | Subbase {s.SubbaseMm:F0} mm ({s.RecommendedBinderPG}).";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم حساب التصميم وفق كود SHC 308." : "SHC 308 design computed.");
    }

    public void RunFlexibleDesign()
    {
        Project.Method = DesignMethod.Flexible;
        Project.FlexibleResult = Aashto93.DesignFlexible(Project.Flexible, Project.Traffic);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"AASHTO 93 Flexible complete — SN req {Project.FlexibleResult.RequiredSN:F2}, prov {Project.FlexibleResult.SNProvided:F2} (AC {Project.FlexibleResult.ACThickness:F1}\" / Base {Project.FlexibleResult.BaseThickness:F1}\" / Subbase {Project.FlexibleResult.SubbaseThickness:F1}\").";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم حساب الرصف المرن AASHTO 93." : "AASHTO 93 Flexible design computed.");
    }

    public void RunRigidDesign()
    {
        Project.Method = DesignMethod.Rigid;
        Project.RigidResult = Aashto93.DesignRigid(Project.Rigid, Project.Traffic);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"AASHTO 93 Rigid complete — slab thickness D = {Project.RigidResult.SlabThickness:F1} in ({Project.RigidResult.SlabThickness * 25.4:F0} mm).";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم حساب الرصف الصلب AASHTO 93." : "AASHTO 93 Rigid design computed.");
    }

    public void RunPcaRigidDesign()
    {
        Project.Method = DesignMethod.PcaRigid;
        Project.PcaRigidResult = PcaRigidEngine.Design(Project.PcaRigid);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"PCA Rigid complete — D = {Project.PcaRigidResult.SlabThickness:F1} in (Fatigue {Project.PcaRigidResult.FatigueDamagePercent:F1}%, Erosion {Project.PcaRigidResult.ErosionDamagePercent:F1}%).";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم حساب الرصف الصلب بطريقة PCA." : "PCA / StreetPave Rigid design computed.");
    }

    public void RunMepdgLiteAnalysis()
    {
        Project.Method = DesignMethod.MepdgLite;
        Project.MepdgLiteResult = MepdgLiteEngine.Analyze(Project.MepdgLite, Project.Traffic);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"MEPDG Lite complete — εt = {Project.MepdgLiteResult.TensileStrainMicro:F1} με, εc = {Project.MepdgLiteResult.CompressiveStrainMicro:F1} με ({Project.MepdgLiteResult.GoverningMode}).";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم إكمال التحليل الميكانيكي MEPDG Lite." : "MEPDG Lite analysis computed.");
    }

    public void RunLccaAnalysis()
    {
        Project.LccaResult = LccaEngine.Evaluate(Project);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        StatusMessage = $"LCCA complete — {Project.LccaResult.RecommendedAlternative} has lowest NPV (saves ${Project.LccaResult.NpvSavings:N0}).";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم حساب تكلفة دورة الحياة LCCA." : "LCCA evaluation computed.");
    }

    public void RunAxleLoadCalculation()
    {
        Project.AxleLoadResult = AxleLoadEngine.Compute(Project.AxleLoad, Project.Traffic);
        RefreshResults();
        var a = Project.AxleLoadResult;
        StatusMessage = Loc.IsArabic
            ? $"تم حساب الأسطول المختلط ومزامنة W18 = {a.Equivalent80kN_ESAL_Millions:F3} M (AASHTO 80kN) | EU 100kN = {a.Equivalent100kN_EU_Millions:F3} M."
            : $"AxleLoad synced — AASHTO 80 kN: {a.Equivalent80kN_ESAL_Millions:F3} M ESAL | EU 100 kN: {a.Equivalent100kN_EU_Millions:F3} M | LCPC 130 kN: {a.Equivalent130kN_LCPC_Millions:F3} M.";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم حساب أحمال المحاور ومزامنة W18." : "AxleLoad computed & synced to project W18.");
    }

    public void RunGeogridDesign()
    {
        Project.GeogridResult = GeogridEngine.Evaluate(Project.Geogrid, Project.Flexible, Project.Traffic);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        var g = Project.GeogridResult;
        StatusMessage = Loc.IsArabic
            ? $"تم تصميم الجيوجريد — مرصوف: {g.PavedUnreinforcedBaseMm:F0}→{g.PavedReinforcedBaseMm:F0} مم | غير مرصوف GH: {g.UnpavedUnreinforcedMm:F0}→{g.UnpavedReinforcedMm:F0} مم | FS={g.SafetyFactorReinf:F2}, Ev2={g.SurfaceEv2ReinfMpa:F0} MPa."
            : $"Geogrid complete — Paved base {g.PavedUnreinforcedBaseMm:F0}→{g.PavedReinforcedBaseMm:F0} mm ({g.PavedBaseReductionPct:F0}% BCR) | Unpaved GH {g.UnpavedUnreinforcedMm:F0}→{g.UnpavedReinforcedMm:F0} mm | FS={g.SafetyFactorReinf:F2}, Ev2={g.SurfaceEv2ReinfMpa:F0} MPa.";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم إكمال تصميم التسليح بالجيوجريد (NAUE)." : "Geogrid / NAUE design computed.");
    }

    public void RunPavementDesigner()
    {
        Project.PaveDesignerResult = PavementDesignerEngine.Design(Project.PaveDesigner);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        var pd = Project.PaveDesignerResult;
        StatusMessage = Loc.IsArabic
            ? $"تم التصميم ({pd.ProjectTypeLabel}) — سماكة البلاطة {pd.RequiredThicknessMm:F0} مم ({pd.RequiredThicknessIn:F1} بوصة) | فواصل {pd.MaxJointSpacingM:F2} م | {pd.DowelRecommendation}."
            : $"{pd.ProjectTypeLabel} complete — Slab D = {pd.RequiredThicknessMm:F0} mm ({pd.RequiredThicknessIn:F1} in) | Max Joint = {pd.MaxJointSpacingM:F2} m ({pd.MaxJointSpacingFt:F1} ft) | {pd.DowelRecommendation}.";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم إكمال تصميم الرصف الخرساني (ACI 330 / ACPA)." : "PavementDesigner calculation complete.");
    }

    public void RunAcpaTools()
    {
        Project.AcpaToolsResult = AcpaToolsEngine.Evaluate(Project.AcpaTools, Project.Traffic);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        var a = Project.AcpaToolsResult;
        StatusMessage = Loc.IsArabic
            ? $"أدوات ACPA — التبخر {a.EvaporationRateKgM2Hr:F2} kg/m²/hr ({a.EvaporationRiskLevel}) | k المكافئ = {a.CompositeKPci:N0} pci | ESAL مرن {a.FlexibleEsalMillions:F2}M / صلب {a.RigidEsalMillions:F2}M."
            : $"ACPA Tools — Evap {a.EvaporationRateKgM2Hr:F2} kg/m²/hr ({a.EvaporationRiskLevel}) | Composite k = {a.CompositeKPci:N0} pci | Flex ESAL {a.FlexibleEsalMillions:F2}M / Rigid {a.RigidEsalMillions:F2}M.";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم حساب أدوات ACPA ومزامنة ESAL." : "ACPA utilities computed & ESAL synced.");
    }

    public void RunOverlayDesign()
    {
        Project.OverlayResult = OverlayEngine.Design(Project.Overlay, Project.Traffic);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        var o = Project.OverlayResult;
        StatusMessage = Loc.IsArabic
            ? $"إعادة التأهيل — كشط {o.MillingDepthMm:F0} مم + طبقة أسفلت جديدة {o.RequiredOverlayMm:F0} مم (SN_eff={o.ExistingEffectiveSN:F2} → SN={o.FinalProvidedSN:F2} ≥ {o.FutureRequiredSN:F2})."
            : $"Overlay complete — Mill {o.MillingDepthMm:F0} mm + New HMA {o.RequiredOverlayMm:F0} mm ({o.RequiredOverlayIn:F1}\") | SN_eff={o.ExistingEffectiveSN:F2} → Final SN={o.FinalProvidedSN:F2} ≥ {o.FutureRequiredSN:F2}.";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم حساب طبقة إعادة التأهيل (Overlay)." : "Overlay rehabilitation design computed.");
    }

    public void RunRigidTypesDesign()
    {
        Project.RigidTypesResult = RigidTypesEngine.Design(Project.RigidTypes, Project.Traffic);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        var rt = Project.RigidTypesResult;
        StatusMessage = $"{rt.TypeDisplayName} — D = {rt.SlabThicknessMm:F0} mm ({rt.SlabThicknessIn:F1}\") | {rt.LongitudinalSteelSpec}";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? $"تم حساب {rt.TypeDisplayName}." : $"{rt.TypeDisplayName} computed.");
    }

    public void RunAirportDesign()
    {
        Project.AirportFaaResult = AirportFaaEngine.Design(Project.AirportFaa);
        RefreshResults();
        ActiveSection = ActiveSection.Results;
        var af = Project.AirportFaaResult;
        StatusMessage = af.PavementType == AirportPavementType.Flexible_P401
            ? $"FAA AC 150/5320-6G Flexible — P-401 {af.SurfaceP401Mm:F0}mm + P-403 {af.StabilizedBaseP403Mm:F0}mm + P-209 {af.CrushedBaseP209Mm:F0}mm + P-154 {af.SubbaseP154Mm:F0}mm (CDF={af.CumulativeDamageFactorCDF:F2})."
            : $"FAA AC 150/5320-6G Rigid — P-501 Slab {af.SlabP501Mm:F0}mm ({af.SlabP501In:F1}\") | Joint ≤ {af.MaxJointSpacingM:F1}m | CDF={af.CumulativeDamageFactorCDF:F2}.";
        SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم حساب تصميم رصف المطار (FAA AC 150/5320-6G)." : "FAA AC 150/5320-6G Airport design computed.");
    }

    public void RunActiveCalculation()
    {
        switch (ActiveSection)
        {
            case ActiveSection.Shc308: RunShc308Design(); break;
            case ActiveSection.Overlay: RunOverlayDesign(); break;
            case ActiveSection.AxleLoad: RunAxleLoadCalculation(); break;
            case ActiveSection.Geogrid: RunGeogridDesign(); break;
            case ActiveSection.PaveDesigner: RunPavementDesigner(); break;
            case ActiveSection.AcpaTools: RunAcpaTools(); break;
            case ActiveSection.Flexible: RunFlexibleDesign(); break;
            case ActiveSection.Rigid: RunRigidDesign(); break;
            case ActiveSection.RigidTypes: RunRigidTypesDesign(); break;
            case ActiveSection.Airport: RunAirportDesign(); break;
            case ActiveSection.PcaRigid: RunPcaRigidDesign(); break;
            case ActiveSection.MepdgLite: RunMepdgLiteAnalysis(); break;
            case ActiveSection.Lcca: RunLccaAnalysis(); break;
            default:
                switch (Project.Method)
                {
                    case DesignMethod.Shc308: RunShc308Design(); break;
                    case DesignMethod.Rigid: RunRigidDesign(); break;
                    case DesignMethod.PcaRigid: RunPcaRigidDesign(); break;
                    case DesignMethod.MepdgLite: RunMepdgLiteAnalysis(); break;
                    default: RunFlexibleDesign(); break;
                }
                break;
        }
    }

    private async void OpenProjectInfoDialog()
    {
        try
        {
            var view = new ProjectInfoView { DataContext = Project };
            await DialogHost.Show(view, "RootDialog");
            StatusMessage = Loc.IsArabic ? $"تم تحديث بيانات المشروع: {Project.ProjectName}" : $"Project info updated: {Project.ProjectName}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Dialog error: {ex.Message}";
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
            SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم حفظ المشروع." : "Project saved.");
    }

    private void OpenProjectDialog()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open Pavement Design Project",
            Filter = "Pavement Project (*.json)|*.json|All Files (*.*)|*.*"
        };
        if (dialog.ShowDialog() == true && LoadProject(dialog.FileName))
            SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم فتح المشروع." : "Project loaded.");
    }

    private void ExportPdfDialog()
    {
        var dialog = new SaveFileDialog
        {
            Title = Loc.IsArabic ? "تصدير تقرير التصميم (PDF)" : "Export Submittal Report (PDF)",
            Filter = "PDF Document (*.pdf)|*.pdf",
            DefaultExt = ".pdf",
            FileName = "PavementDesignSubmittal.pdf"
        };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                ReportExporter.ExportPdf(Project, dialog.FileName, Loc.IsArabic);
                StatusMessage = Loc.IsArabic ? $"تم تصدير تقرير PDF: {dialog.FileName}" : $"PDF submittal exported to {dialog.FileName}";
                SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم تصدير تقرير PDF بنجاح." : "PDF report exported.");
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
            Title = Loc.IsArabic ? "تصدير تقرير التصميم (HTML)" : "Export Submittal Report (HTML)",
            Filter = "HTML Report (*.html)|*.html",
            DefaultExt = ".html",
            FileName = "PavementDesignSubmittal.html"
        };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                ReportExporter.ExportHtml(Project, dialog.FileName, Loc.IsArabic);
                StatusMessage = Loc.IsArabic ? $"تم تصدير تقرير HTML: {dialog.FileName}" : $"HTML submittal exported to {dialog.FileName}";
                SnackbarMessageQueue.Enqueue(Loc.IsArabic ? "تم تصدير تقرير HTML بنجاح." : "HTML report exported.");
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
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch { }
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
            ActiveSection = Project.Method switch
            {
                DesignMethod.Shc308 => ActiveSection.Shc308,
                DesignMethod.Rigid => ActiveSection.Rigid,
                DesignMethod.PcaRigid => ActiveSection.PcaRigid,
                DesignMethod.MepdgLite => ActiveSection.MepdgLite,
                _ => ActiveSection.Flexible
            };
            StatusMessage = $"Loaded {path}";
            return true;
        }
        catch (Exception ex) { StatusMessage = $"Load failed: {ex.Message}"; return false; }
    }

    public void NewProject()
    {
        Project = new PavementProject();
        ActiveSection = ActiveSection.Shc308;
        StatusMessage = Loc.IsArabic ? "تم إنشاء مشروع جديد." : "New project created.";
        SnackbarMessageQueue.Enqueue(StatusMessage);
    }

    private void RefreshNavigation()
    {
        OnPropertyChanged(nameof(IsShc308));
        OnPropertyChanged(nameof(IsOverlay));
        OnPropertyChanged(nameof(IsAxleLoad));
        OnPropertyChanged(nameof(IsGeogrid));
        OnPropertyChanged(nameof(IsPaveDesigner));
        OnPropertyChanged(nameof(IsAcpaTools));
        OnPropertyChanged(nameof(IsFlexible));
        OnPropertyChanged(nameof(IsRigid));
        OnPropertyChanged(nameof(IsRigidTypes));
        OnPropertyChanged(nameof(IsAirport));
        OnPropertyChanged(nameof(IsPcaRigid));
        OnPropertyChanged(nameof(IsMepdgLite));
        OnPropertyChanged(nameof(IsLcca));
        OnPropertyChanged(nameof(IsCharts));
        OnPropertyChanged(nameof(IsResults));
    }

    private void RefreshResults()
    {
        OnPropertyChanged(nameof(ShcResult));
        OnPropertyChanged(nameof(OverlayResult));
        OnPropertyChanged(nameof(AxleResult));
        OnPropertyChanged(nameof(GeogridResult));
        OnPropertyChanged(nameof(PaveDesignerResult));
        OnPropertyChanged(nameof(AcpaToolsResult));
        OnPropertyChanged(nameof(FlexResult));
        OnPropertyChanged(nameof(RigidResult));
        OnPropertyChanged(nameof(RigidTypesResult));
        OnPropertyChanged(nameof(AirportFaaResult));
        OnPropertyChanged(nameof(PcaResult));
        OnPropertyChanged(nameof(MepdgResult));
        OnPropertyChanged(nameof(LccaResult));
        OnPropertyChanged(nameof(HasNoResults));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
