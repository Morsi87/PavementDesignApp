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
        ["AppTitle"] = "Pavement Structural Design Suite — SHC 308 · AASHTO 93 · PCA · ACI 330 · MEPDG · LCCA",
        ["TopTitle"] = "Pavement Structural Design Suite — SHC 308 · AASHTO 93 · PCA · MEPDG · LCCA",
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
        ["NavOverlay"] = "Overlay & Rehabilitation",
        ["NavAxleLoad"] = "Mixed-Fleet Axle ESAL",
        ["NavGeogrid"] = "Geogrid Stabilization",
        ["NavPaveDesigner"] = "Concrete Slabs (ACI 330)",
        ["NavAcpaTools"] = "Field Utilities (Evap · k · ESAL)",
        ["NavFlexible"] = "AASHTO 93 Flexible",
        ["NavRigid"] = "AASHTO 93 Rigid",
        ["NavRigidTypes"] = "Rigid Types (JPCP/JRCP/CRCP/RCC)",
        ["NavAirport"] = "Airport (FAA AC 150/5320-6G)",
        ["NavPcaRigid"] = "PCA Rigid (Fatigue/Erosion)",
        ["NavMepdgLite"] = "Mechanistic-Empirical (ME)",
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

        ["OverlayHeader"] = "AASHTO 1993 — ASPHALT OVERLAY & REHABILITATION DESIGN (SNeff / MILL & FILL)",
        ["OverlayExistingCard"] = "EXISTING PAVEMENT STRUCTURE & CONDITION SURVEY",
        ["OverlayFutureCard"] = "FUTURE TRAFFIC, MILLING & OVERLAY PARAMETERS",

        ["ProjectInfoTitle"] = "PROJECT & SUBMITTAL COVER SHEET",
        ["ProjectNameHint"] = "Project Name",
        ["ProjectLocationHint"] = "City / Location",
        ["ProjectAuthorityHint"] = "Approving Authority (RGA / MODON / RCJY / Municipality)",
        ["ProjectDesignerHint"] = "Designed By",
        ["ProjectReviewerHint"] = "Reviewed By",
        ["ProjectDocNoHint"] = "Document / Submittal No.",

        ["FlexHeader"] = "AASHTO 1993 — FLEXIBLE PAVEMENT INPUTS",
        ["RigidHeader"] = "AASHTO 1993 — RIGID PAVEMENT INPUTS",
        ["RigidTypesHeader"] = "RIGID PAVEMENT TYPES — JPCP · JRCP · CRCP · RCC (SLAB, STEEL & JOINTS)",
        ["RigidTypesSelectCard"] = "PAVEMENT TYPE, CONCRETE & SUBGRADE PARAMETERS",
        ["RigidTypesSteelCard"] = "REINFORCEMENT, JOINTING & FRICTION PARAMETERS",
        ["AirportHeader"] = "AIRPORT PAVEMENT DESIGN — FAA AC 150/5320-6G (FLEXIBLE P-401 & RIGID P-501)",
        ["AirportAircraftCard"] = "DESIGN AIRCRAFT, GEAR & TRAFFIC (20-YEAR CDF)",
        ["AirportPavementCard"] = "PAVEMENT TYPE, SUBGRADE & MATERIAL PROPERTIES",
        ["PcaHeader"] = "PCA (1984) — RIGID PAVEMENT FATIGUE & EROSION INPUTS",
        ["MepdgHeader"] = "MECHANISTIC-EMPIRICAL — LAYERED ELASTIC ANALYSIS",
        ["LccaHeader"] = "LIFE-CYCLE COST ANALYSIS (DETERMINISTIC NPV / EUAC)",
        ["ChartsHeader"] = "DESIGN SENSITIVITY CHARTS",
        ["TrafficHeader"] = "TRAFFIC & AXLE LOAD PARAMETERS (SHARED)",
        ["AxleHeader"] = "MIXED-FLEET AXLE EQUIVALENCY (AASHTO 80 kN · EU 100 kN · LCPC 130 kN)",
        ["AxleSettingsCard"] = "REFERENCE GUIDELINE & DAMAGE PARAMETERS",
        ["AxleFleetCard"] = "MIXED VEHICLE / AXLE FLEET TABLE",
        ["AxleSyncBtn"] = "Compute & Sync to Project W18",
        ["GeogridHeader"] = "GEOSYNTHETIC STABILIZATION (AASHTO 93 PAVED · MODIFIED GIROUD-HAN UNPAVED · BEARING & Ev2)",
        ["GeogridPavedCard"] = "1. PAVED ROAD — AASHTO 1993 GEOGRID BASE STABILIZATION (LCR / TBR)",
        ["GeogridUnpavedCard"] = "2. UNPAVED ROAD / WORKING PLATFORM — MODIFIED GIROUD-HAN (2004)",
        ["GeogridBearingCard"] = "3. BEARING CAPACITY & PLATE MODULUS Ev2 CHECK",
        ["PaveDesignerHeader"] = "CONCRETE SLAB DESIGN — PARKING (ACI 330R) · STREETS (PCA) · INDUSTRIAL / INTERMODAL",
        ["PaveDesignerTypeCard"] = "PROJECT TYPE & TRAFFIC / EQUIPMENT PRESET",
        ["PaveDesignerMatCard"] = "CONCRETE, SUBGRADE, SUBBASE & JOINTS",
        ["PaveDesignerLoadCard"] = "LOADING & RELIABILITY PARAMETERS",
        ["AcpaToolsHeader"] = "FIELD & SUBGRADE UTILITIES — EVAPORATION RATE (ACI 305R) · COMPOSITE k · ESAL",
        ["AcpaEvapCard"] = "1. CONCRETE EVAPORATION RATE (ACI 305R / MENZEL — HOT WEATHER)",
        ["AcpaKValCard"] = "2. SUBGRADE & COMPOSITE k-VALUE CALCULATOR (AASHTO 1993)",
        ["AcpaEsalCard"] = "3. QUICK ESAL CALCULATOR (FLEXIBLE vs. RIGID)",

        ["NoResultsTitle"] = "No design results yet",
        ["NoResultsDesc"] = "Choose a design module and click 'Compute Design' to calculate pavement thickness.",
        ["StatusReady"] = "Ready — choose a design module, configure inputs, and click Compute Design."
    };

    private static readonly Dictionary<string, string> Ar = new()
    {
        ["AppTitle"] = "برنامج التصميم الإنشائي للرصف — SHC 308 · AASHTO 93 · PCA · ACI 330 · MEPDG · LCCA",
        ["TopTitle"] = "برنامج التصميم الإنشائي للرصف — SHC 308 · AASHTO 93 · PCA · MEPDG · LCCA",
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
        ["NavOverlay"] = "إعادة التأهيل والكشط (Overlay)",
        ["NavAxleLoad"] = "أحمال المحاور المختلطة (ESAL)",
        ["NavGeogrid"] = "التسليح بالجيوجريد (Geogrid)",
        ["NavPaveDesigner"] = "البلاطات الخرسانية (ACI 330)",
        ["NavAcpaTools"] = "أدوات الموقع (تبخر · k · ESAL)",
        ["NavFlexible"] = "رصف مرن (AASHTO 93)",
        ["NavRigid"] = "رصف صلب (AASHTO 93)",
        ["NavRigidTypes"] = "أنواع الرصف الصلب (JPCP/JRCP/CRCP/RCC)",
        ["NavAirport"] = "المطارات (FAA AC 150/5320-6G)",
        ["NavPcaRigid"] = "رصف صلب (طريقة PCA)",
        ["NavMepdgLite"] = "تحليل ميكانيكي تجريبي (ME)",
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

        ["OverlayHeader"] = "تصميم طبقات إعادة التأهيل والكشط وإعادة السفلته — AASHTO 1993 (SNeff / Mill & Fill)",
        ["OverlayExistingCard"] = "قطاع الرصف القائم وتقييم الحالة الإنشائية",
        ["OverlayFutureCard"] = "المرور المستقبلي وعمق الكشط ومعاملات الطبقة الجديدة",

        ["ProjectInfoTitle"] = "بيانات المشروع وغلاف التقرير الفني",
        ["ProjectNameHint"] = "اسم المشروع",
        ["ProjectLocationHint"] = "المدينة / الموقع",
        ["ProjectAuthorityHint"] = "الجهة المعتمدة (الهيئة العامة للطرق RGA / مدن / الهيئة الملكية / الأمانة)",
        ["ProjectDesignerHint"] = "إعداد المهندس",
        ["ProjectReviewerHint"] = "مراجعة",
        ["ProjectDocNoHint"] = "رقم الوثيقة / التقديم",

        ["FlexHeader"] = "مدخلات الرصف المرن — AASHTO 1993",
        ["RigidHeader"] = "مدخلات الرصف الصلب — AASHTO 1993",
        ["RigidTypesHeader"] = "حاسبة أنواع الرصف الصلب — JPCP · JRCP · CRCP · RCC (السماكة والتسليح والفواصل)",
        ["RigidTypesSelectCard"] = "نوع الرصف الصلب وخصائص الخرسانة والتربة",
        ["RigidTypesSteelCard"] = "معاملات التسليح والفواصل والاحتكاك",
        ["AirportHeader"] = "تصميم رصف المطارات والمدارج — FAA AC 150/5320-6G (مرن P-401 وصلب P-501)",
        ["AirportAircraftCard"] = "الطائرة التصميمية وتشكيل العجلات والرحلات السنوية (CDF)",
        ["AirportPavementCard"] = "نوع الرصف والتربة التأسيسية وخصائص المواد",
        ["PcaHeader"] = "مدخلات الرصف الصلب — طريقة PCA (1984)",
        ["MepdgHeader"] = "التحليل الميكانيكي التجريبي — الطبقات المرنة",
        ["LccaHeader"] = "تحليل تكلفة دورة الحياة (LCCA — صافي القيمة الحالية NPV)",
        ["ChartsHeader"] = "الرسوم البيانية وحساسية التصميم",
        ["TrafficHeader"] = "بيانات المرور وأحمال المحاور (مشترك)",
        ["AxleHeader"] = "حاسبة أحمال المحاور المختلطة (AASHTO 80 kN · EU 100 kN · LCPC 130 kN)",
        ["AxleSettingsCard"] = "المعيار المرجعي ومعاملات الضرر",
        ["AxleFleetCard"] = "جدول الأسطول المختلط وأحمال المحاور",
        ["AxleSyncBtn"] = "حساب ومزامنة مع W18 للمشروع",
        ["GeogridHeader"] = "التسليح بالجيوجريد (رصف مرن AASHTO · غير مرصوف Giroud-Han · قدرة التحمل Ev2)",
        ["GeogridPavedCard"] = "1. الطرق المرصوفة — تحسين طبقة الأساس بالجيوجريد (AASHTO 1993 LCR / TBR)",
        ["GeogridUnpavedCard"] = "2. الطرق غير المرصوفة ومنصات العمل — طريقة Giroud-Han (2004) المعدلة",
        ["GeogridBearingCard"] = "3. فحص قدرة التحمل ومعامل اللوح Ev2",
        ["PaveDesignerHeader"] = "تصميم البلاطات الخرسانية — مواقف (ACI 330R) · شوارع (PCA) · ساحات صناعية وموانئ",
        ["PaveDesignerTypeCard"] = "نوع المشروع وقالب المرور / المعدات",
        ["PaveDesignerMatCard"] = "خصائص الخرسانة والتربة وما تحت الأساس والفواصل",
        ["PaveDesignerLoadCard"] = "معاملات الأحمال والموثوقية",
        ["AcpaToolsHeader"] = "أدوات الموقع والتربة — معدل التبخر (ACI 305R) · معامل رد فعل التربة k · حاسبة ESAL",
        ["AcpaEvapCard"] = "1. معدل تبخر ماء الخرسانة (ACI 305R / Menzel — الأجواء الحارة)",
        ["AcpaKValCard"] = "2. حاسبة معامل رد فعل التربة k المكافئ (AASHTO 1993)",
        ["AcpaEsalCard"] = "3. الحاسبة السريعة للأحمال المكافئة ESAL (مرن وصلب)",

        ["NoResultsTitle"] = "لا توجد نتائج تصميم بعد",
        ["NoResultsDesc"] = "اختر وحدة تصميم ثم اضغط «حساب التصميم» لإظهار النتائج.",
        ["StatusReady"] = "جاهز — اختر وحدة التصميم، أدخل البيانات، ثم اضغط «حساب التصميم»."
    };
}
