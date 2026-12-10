using System.ComponentModel;
using System.Windows;

namespace PavementDesignApp.Services;

public class LocalizationService : INotifyPropertyChanged
{
    public static LocalizationService Instance { get; } = new();

    private bool _isArabic;

    public bool IsArabic
    {
        get => _isArabic;
        set
        {
            if (_isArabic == value) return;
            _isArabic = value;
            OnPropertyChanged(nameof(IsArabic));
            OnPropertyChanged(nameof(FlowDirection));
            OnPropertyChanged(nameof(LanguageToggleLabel));
            OnPropertyChanged("Item[]");
        }
    }

    public FlowDirection FlowDirection => IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    public string LanguageToggleLabel => IsArabic ? "English" : "عربي";

    public void ToggleLanguage() => IsArabic = !IsArabic;

    public string this[string key]
    {
        get => Get(key);
        set { /* no-op for WPF properties that default to TwoWay */ }
    }

    public string Get(string key)
    {
        if (IsArabic && Ar.TryGetValue(key, out string? arVal)) return arVal;
        if (En.TryGetValue(key, out string? enVal)) return enVal;
        return key;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string name)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private static readonly Dictionary<string, string> En = new()
    {
        ["AppTitle"] = "Pavement Design Suite — SHC 308 · AASHTO 93 · PCA · MEPDG · LCCA",
        ["TopTitle"] = "Pavement Design Suite — SHC 308 · AASHTO 93 · PCA · MEPDG · LCCA",
        ["BtnNew"] = "New",
        ["BtnOpen"] = "Open",
        ["BtnSave"] = "Save",
        ["BtnProjectInfo"] = "Project Info",
        ["BtnExportPdf"] = "Export PDF Report",
        ["BtnExportHtml"] = "Export HTML Report",
        ["BtnCompute"] = "Compute Design",
        ["BtnResults"] = "Results",
        ["BtnEditTraffic"] = "Edit Traffic & Axles",
        ["BtnRefreshCharts"] = "Refresh Charts",
        ["BtnDone"] = "DONE",

        ["NavDesignModules"] = "DESIGN MODULES",
        ["NavShc308"] = "SHC 308 (Empirical + ME)",
        ["NavAxleLoad"] = "AxleLoad (Mixed Fleet)",
        ["NavGeogrid"] = "Geogrid / NAUE Suite",
        ["NavPaveDesigner"] = "PavementDesigner (ACI/ACPA)",
        ["NavAcpaTools"] = "ACPA Tools (Evap · k · ESAL)",
        ["NavFlexible"] = "AASHTO 93 Flexible",
        ["NavRigid"] = "AASHTO 93 Rigid",
        ["NavPcaRigid"] = "PCA Rigid (StreetPave)",
        ["NavMepdgLite"] = "MEPDG Lite (Elastic)",
        ["NavEconomicsOutput"] = "ECONOMICS & OUTPUT",
        ["NavLcca"] = "LCCA (Cost Analysis)",
        ["NavCharts"] = "Design Charts",
        ["NavResults"] = "Design Results",
        ["NavTrafficShared"] = "TRAFFIC (SHARED)",
        ["LabelDesignW18"] = "Design W18: ",

        ["ShcHeader"] = "SHC 308 — SAUDI HIGHWAY CODE PAVEMENT DESIGN (EMPIRICAL + ME)",
        ["ShcSiteCard"] = "SITE, SUBGRADE & CLIMATE (SHC 308)",
        ["ShcTrafficCard"] = "AXLE LOADING & TRAFFIC (SHC 308 / AASHTO LEF)",
        ["ShcMethodCard"] = "DESIGN & CATALOGUE PARAMETERS",
        ["ShcPresetLabel"] = "Design Vehicle / Loading Preset",
        ["ShcRegionLabel"] = "KSA Climate Region (PG Binder)",
        ["ShcFacilityLabel"] = "Facility / Road Class",
        ["ShcAdttHint"] = "Heavy Vehicles / Day (ADTT, both dir.)",
        ["ShcCbrHint"] = "Design Soaked Subgrade CBR (%)",
        ["ShcDesignLifeHint"] = "Design Period (years)",
        ["ShcGrowthHint"] = "Annual Traffic Growth Rate (%)",
        ["ShcDirHint"] = "Directional Distribution (%)",
        ["ShcLaneHint"] = "Lane Distribution (%)",
        ["ShcFrontAxleHint"] = "Front Single Axle Load (tons)",
        ["ShcRearAxleHint"] = "Rear Axle Load (tons)",
        ["ShcRearIsTandem"] = "Rear Axle is Tandem (3-axle truck)",
        ["ShcReliabilityHint"] = "Design Reliability R (%)",
        ["ShcAcModulusHint"] = "AC Dynamic Modulus E₁ (psi)",
        ["ShcApplyPreset"] = "Apply Vehicle Preset",

        ["ProjectInfoTitle"] = "PROJECT & SUBMITTAL COVER SHEET",
        ["ProjectNameHint"] = "Project Name",
        ["ProjectLocationHint"] = "City / Location",
        ["ProjectAuthorityHint"] = "Approving Authority (RGA / MODON / RCJY / Municipality)",
        ["ProjectDesignerHint"] = "Designed By",
        ["ProjectReviewerHint"] = "Reviewed By",
        ["ProjectDocNoHint"] = "Document / Submittal No.",

        ["FlexHeader"] = "AASHTO 1993 — FLEXIBLE PAVEMENT INPUTS",
        ["RigidHeader"] = "AASHTO 1993 — RIGID PAVEMENT INPUTS",
        ["PcaHeader"] = "PCA / STREETPAVE — RIGID PAVEMENT INPUTS",
        ["MepdgHeader"] = "MEPDG LITE — LAYERED ELASTIC ANALYSIS",
        ["LccaHeader"] = "LIFE-CYCLE COST ANALYSIS (LCCA — FHWA REALCOST)",
        ["ChartsHeader"] = "DESIGN SENSITIVITY CHARTS",
        ["TrafficHeader"] = "TRAFFIC & AXLE LOAD PARAMETERS (SHARED)",
        ["AxleHeader"] = "AXLELOAD CALCULATOR — MIXED FLEET (AASHTO 80 kN · EU 100 kN · LCPC 130 kN)",
        ["AxleSettingsCard"] = "REFERENCE GUIDELINE & DAMAGE PARAMETERS",
        ["AxleFleetCard"] = "MIXED VEHICLE / AXLE FLEET TABLE",
        ["AxleSyncBtn"] = "Compute & Sync to Project W18",
        ["GeogridHeader"] = "GEOGRID REINFORCEMENT SUITE (NAUE: AASHTO PAVED · MODIFIED GIROUD-HAN UNPAVED · BEARING CAPACITY)",
        ["GeogridPavedCard"] = "1. PAVED ROAD — AASHTO 1993 GEOGRID BASE STABILIZATION (LCR / TBR)",
        ["GeogridUnpavedCard"] = "2. UNPAVED ROAD / WORKING PLATFORM — MODIFIED GIROUD-HAN (2004)",
        ["GeogridBearingCard"] = "3. BEARING CAPACITY & PLATE MODULUS Ev2 CHECK",
        ["PaveDesignerHeader"] = "PAVEMENTDESIGNER — CONCRETE PARKING (ACI 330) · STREETS (ACPA) · INTERMODAL / INDUSTRIAL",
        ["PaveDesignerTypeCard"] = "PROJECT TYPE & TRAFFIC / EQUIPMENT PRESET",
        ["PaveDesignerMatCard"] = "CONCRETE, SUBGRADE, SUBBASE & JOINTS",
        ["PaveDesignerLoadCard"] = "LOADING & RELIABILITY PARAMETERS",
        ["AcpaToolsHeader"] = "ACPA ENGINEERING UTILITIES — EVAPORATION RATE (ACI 305R) · COMPOSITE k-VALUE · ESAL",
        ["AcpaEvapCard"] = "1. CONCRETE EVAPORATION RATE (ACI 305R / MENZEL — HOT WEATHER)",
        ["AcpaKValCard"] = "2. SUBGRADE & COMPOSITE k-VALUE CALCULATOR (ACPA / AASHTO)",
        ["AcpaEsalCard"] = "3. ACPA QUICK ESAL CALCULATOR (FLEXIBLE vs. RIGID)",

        ["NoResultsTitle"] = "No design results yet",
        ["NoResultsDesc"] = "Choose a design module (SHC 308, AASHTO 93, PCA Rigid, MEPDG Lite, or LCCA) and click 'Compute Design'.",
        ["StatusReady"] = "Ready — choose a design module, configure inputs, and click Compute Design."
    };

    private static readonly Dictionary<string, string> Ar = new()
    {
        ["AppTitle"] = "برنامج تصميم الرصف — الكود السعودي SHC 308 · AASHTO 93 · PCA · MEPDG · LCCA",
        ["TopTitle"] = "برنامج تصميم الرصف — SHC 308 · AASHTO 93 · PCA · MEPDG · LCCA",
        ["BtnNew"] = "جديد",
        ["BtnOpen"] = "فتح",
        ["BtnSave"] = "حفظ",
        ["BtnProjectInfo"] = "بيانات المشروع",
        ["BtnExportPdf"] = "تصدير تقرير PDF",
        ["BtnExportHtml"] = "تصدير تقرير HTML",
        ["BtnCompute"] = "حساب التصميم",
        ["BtnResults"] = "النتائج",
        ["BtnEditTraffic"] = "تعديل المرور والأحمال",
        ["BtnRefreshCharts"] = "تحديث الرسوم",
        ["BtnDone"] = "تم",

        ["NavDesignModules"] = "وحدات التصميم",
        ["NavShc308"] = "الكود السعودي SHC 308",
        ["NavAxleLoad"] = "حاسبة أحمال المحاور (AxleLoad)",
        ["NavGeogrid"] = "التسليح بالجيوجريد (NAUE)",
        ["NavPaveDesigner"] = "تصميم الخرسانة (ACI 330 / ACPA)",
        ["NavAcpaTools"] = "أدوات ACPA (تبخر · k · ESAL)",
        ["NavFlexible"] = "رصف مرن (AASHTO 93)",
        ["NavRigid"] = "رصف صلب (AASHTO 93)",
        ["NavPcaRigid"] = "رصف صلب (PCA / StreetPave)",
        ["NavMepdgLite"] = "تحليل ميكانيكي (MEPDG Lite)",
        ["NavEconomicsOutput"] = "التكلفة والمخرجات",
        ["NavLcca"] = "تحليل تكلفة دورة الحياة (LCCA)",
        ["NavCharts"] = "الرسوم البيانية",
        ["NavResults"] = "نتائج التصميم",
        ["NavTrafficShared"] = "المرور (مشترك)",
        ["LabelDesignW18"] = "الحمل التصميمي W18: ",

        ["ShcHeader"] = "تصميم الرصف وفق الكود السعودي للطرق SHC 308 (تجريبي + ميكانيكي)",
        ["ShcSiteCard"] = "الموقع والتربة التأسيسية والمناخ (SHC 308)",
        ["ShcTrafficCard"] = "أحمال المحاور وحساب المرور (SHC 308 / معامل التكافؤ LEF)",
        ["ShcMethodCard"] = "معاملات التصميم والكتالوج",
        ["ShcPresetLabel"] = "نوع المركبة / الحمل التصميمي",
        ["ShcRegionLabel"] = "المنطقة المناخية (درجة البيتومين PG)",
        ["ShcFacilityLabel"] = "تصنيف الطريق / الساحة",
        ["ShcAdttHint"] = "عدد الشاحنات يومياً (ADTT - الاتجاهين)",
        ["ShcCbrHint"] = "نسبة تحمل التربة المغمورة CBR (%)",
        ["ShcDesignLifeHint"] = "العمر التصميمي (سنة)",
        ["ShcGrowthHint"] = "معدل النمو المروري السنوي (%)",
        ["ShcDirHint"] = "معامل التوزيع الاتجاهي (%)",
        ["ShcLaneHint"] = "معامل التوزيع على الحارة (%)",
        ["ShcFrontAxleHint"] = "حمل المحور الأمامي المفرد (طن)",
        ["ShcRearAxleHint"] = "حمل المحور الخلفي (طن)",
        ["ShcRearIsTandem"] = "المحور الخلفي ترادفي (شاحنة 3 محاور)",
        ["ShcReliabilityHint"] = "درجة الموثوقية R (%)",
        ["ShcAcModulusHint"] = "معامل المرونة للأسفلت E₁ (psi)",
        ["ShcApplyPreset"] = "تطبيق بيانات المركبة",

        ["ProjectInfoTitle"] = "بيانات المشروع وغلاف التقرير الفني",
        ["ProjectNameHint"] = "اسم المشروع",
        ["ProjectLocationHint"] = "المدينة / الموقع",
        ["ProjectAuthorityHint"] = "الجهة المعتمدة (الهيئة العامة للطرق RGA / مدن / الهيئة الملكية / الأمانة)",
        ["ProjectDesignerHint"] = "إعداد المهندس",
        ["ProjectReviewerHint"] = "مراجعة",
        ["ProjectDocNoHint"] = "رقم الوثيقة / التقديم",

        ["FlexHeader"] = "مدخلات الرصف المرن — AASHTO 1993",
        ["RigidHeader"] = "مدخلات الرصف الصلب — AASHTO 1993",
        ["PcaHeader"] = "مدخلات الرصف الصلب — طريقة PCA / StreetPave",
        ["MepdgHeader"] = "التحليل الميكانيكي المرن — MEPDG Lite",
        ["LccaHeader"] = "تحليل تكلفة دورة الحياة (LCCA — FHWA RealCost)",
        ["ChartsHeader"] = "الرسوم البيانية وحساسية التصميم",
        ["TrafficHeader"] = "بيانات المرور وأحمال المحاور (مشترك)",
        ["AxleHeader"] = "حاسبة أحمال المحاور المختلطة — AxleLoad (AASHTO 80 kN · EU 100 kN · LCPC 130 kN)",
        ["AxleSettingsCard"] = "المعيار المرجعي ومعاملات الضرر",
        ["AxleFleetCard"] = "جدول الأسطول المختلط وأحمال المحاور",
        ["AxleSyncBtn"] = "حساب ومزامنة مع W18 للمشروع",
        ["GeogridHeader"] = "تصميم التسليح بالجيوجريد — NAUE (رصف مرن AASHTO · غير مرصوف Giroud-Han · قدرة التحمل Ev2)",
        ["GeogridPavedCard"] = "1. الطرق المرصوفة — تحسين طبقة الأساس بالجيوجريد (AASHTO 1993 LCR / TBR)",
        ["GeogridUnpavedCard"] = "2. الطرق غير المرصوفة ومنصات العمل — طريقة Giroud-Han (2004) المعدلة",
        ["GeogridBearingCard"] = "3. فحص قدرة التحمل ومعامل اللوح Ev2",
        ["PaveDesignerHeader"] = "تصميم الرصف الخرساني — مواقف (ACI 330) · شوارع (ACPA StreetPave) · ساحات صناعية وموانئ (Intermodal)",
        ["PaveDesignerTypeCard"] = "نوع المشروع وقالب المرور / المعدات",
        ["PaveDesignerMatCard"] = "خصائص الخرسانة والتربة وما تحت الأساس والفواصل",
        ["PaveDesignerLoadCard"] = "معاملات الأحمال والموثوقية",
        ["AcpaToolsHeader"] = "أدوات ACPA الهندسية — معدل التبخر (ACI 305R) · معامل رد فعل التربة k · حاسبة ESAL",
        ["AcpaEvapCard"] = "1. معدل تبخر ماء الخرسانة (ACI 305R / Menzel — الأجواء الحارة)",
        ["AcpaKValCard"] = "2. حاسبة معامل رد فعل التربة k المكافئ (ACPA / AASHTO)",
        ["AcpaEsalCard"] = "3. حاسبة ACPA السريعة للأحمال المكافئة ESAL (مرن وصلب)",

        ["NoResultsTitle"] = "لا توجد نتائج تصميم بعد",
        ["NoResultsDesc"] = "اختر وحدة تصميم (SHC 308 أو AASHTO 93 أو PCA أو MEPDG Lite أو LCCA) ثم اضغط «حساب التصميم».",
        ["StatusReady"] = "جاهز — اختر وحدة التصميم، أدخل البيانات، ثم اضغط «حساب التصميم»."
    };
}
