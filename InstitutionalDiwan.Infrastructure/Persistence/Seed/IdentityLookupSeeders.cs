using InstitutionalDiwan.Domain.Entities.Identity;

namespace InstitutionalDiwan.Infrastructure.Persistence.Seed;

/// <summary>Seeds the user scope type lookup (Order 41, every environment).</summary>
public sealed class UserScopeTypeSeeder : LookupSeederBase<UserScopeType>
{
    public override int Order => 41;

    protected override IReadOnlyList<(int Id, string Desc, string DescAr)> Catalog { get; } = new (int, string, string)[]
    {
        (UserScopeType.DepartmentId, "Own department", "الدائرة"),
        (UserScopeType.DepartmentTreeId, "Department and sub-departments", "الدائرة والفروع"),
        (UserScopeType.InstitutionId, "Whole institution", "المؤسسة"),
        (UserScopeType.SystemId, "System", "النظام"),
    };

    protected override UserScopeType BuildItem(int id, string desc, string descAr) =>
        UserScopeType.Create(id, desc, descAr).Value;
}

/// <summary>Seeds the department assignment type lookup (Order 42, every environment).</summary>
public sealed class AssignmentTypeSeeder : LookupSeederBase<AssignmentType>
{
    public override int Order => 42;

    protected override IReadOnlyList<(int Id, string Desc, string DescAr)> Catalog { get; } = new (int, string, string)[]
    {
        (AssignmentType.PrimaryId, "Primary", "أساسي"),
        (AssignmentType.AdditionalId, "Additional", "إضافي"),
    };

    protected override AssignmentType BuildItem(int id, string desc, string descAr) =>
        AssignmentType.Create(id, desc, descAr).Value;
}

/// <summary>Seeds the employee job-title lookup (Order 44, every environment).</summary>
public sealed class JobTitleSeeder : LookupSeederBase<JobTitle>
{
    public override int Order => 44;

    // Ids 1001+ are the institution's judicial/administrative titles, appended after the original
    // generic ten. They start high so they never collide with the ids the HR migration assigned to
    // legacy free-text titles. Seeding is insert-only: ids are stable and must never be reordered.
    protected override IReadOnlyList<(int Id, string Desc, string DescAr)> Catalog { get; } = new (int, string, string)[]
    {
        (JobTitle.DirectorGeneralId, "Director general", "المدير العام"),
        (JobTitle.DirectorateDirectorId, "Directorate director", "مدير مديرية"),
        (JobTitle.DepartmentHeadId, "Department head", "رئيس قسم"),
        (JobTitle.SectionHeadId, "Section head", "رئيس شعبة"),
        (JobTitle.AdministrativeOfficerId, "Administrative officer", "موظف إداري"),
        (JobTitle.LegalAdvisorId, "Legal advisor", "مستشار قانوني"),
        (JobTitle.AccountantId, "Accountant", "محاسب"),
        (JobTitle.AdministrativeClerkId, "Administrative clerk", "كاتب إداري"),
        (JobTitle.InformationTechnologySpecialistId, "Information technology specialist", "مختص تقنية معلومات"),
        (JobTitle.ArchiveClerkId, "Archive clerk", "أمين أرشيف"),

        (1001, "Judge", "قاضي"),
        (1002, "Court registrar", "كاتب قوس"),
        (1003, "Court usher", "آذن"),
        (1004, "Head of the Diwan", "رئيس الديوان"),
        (1005, "Diwan assistant", "مساعد الديوان"),
        (1006, "Copyist", "ناسخ"),
        (1007, "Deputy public prosecutor", "معاون رئيس النيابة"),
        (1008, "Public prosecutor", "رئيس النيابة"),
        (1009, "Archive officer", "موظف أرشيف"),
        (1010, "Investigating judge", "قاضي التحقيق"),
        (1011, "Enforcement judge", "قاضي التنفيذ"),
        (1012, "Enforcement director", "مدير التنفيذ"),
        (1013, "Enforcement officer", "مأمور التنفيذ"),
        (1014, "Information desk officer", "موظف استعلامات"),
        (1015, "Case-files storekeeper", "أمين مستودع الأضابير"),
        (1016, "Inspection officer", "موظف تفتيش"),
        (1017, "Guard", "حرس"),
        (1018, "Chief guard", "رئيس حرس"),
        (1019, "Department director", "رئيس الدائرة"),
        (1020, "Services technician", "فني خدمات"),
        (1021, "Maintenance worker", "عامل صيانة"),
        (1022, "Service driver", "سائق خدمة"),
        (1023, "Attendant", "مستخدم"),
        (1024, "Data analyst", "محلل بيانات"),
        (1025, "Data entry clerk", "مدخل بيانات"),
        (1026, "Attendance records preparer", "معد سجلات الدوام"),
        (1027, "Minutes clerk", "محضر"),
        (1028, "Messenger", "مراسل"),
    };

    protected override JobTitle BuildItem(int id, string desc, string descAr) =>
        JobTitle.Create(id, desc, descAr).Value;
}

/// <summary>Seeds the employment contract type lookup (Order 45, every environment).</summary>
public sealed class ContractTypeSeeder : LookupSeederBase<ContractType>
{
    public override int Order => 45;

    protected override IReadOnlyList<(int Id, string Desc, string DescAr)> Catalog { get; } = new (int, string, string)[]
    {
        (ContractType.PermanentId, "Permanent", "دائم"),
        (ContractType.FixedTermId, "Fixed term", "محدد المدة"),
        (ContractType.TemporaryId, "Temporary", "مؤقت"),
        (ContractType.ConsultantId, "Consultant", "استشاري"),
        (ContractType.TraineeId, "Trainee", "متدرب"),
    };

    protected override ContractType BuildItem(int id, string desc, string descAr) =>
        ContractType.Create(id, desc, descAr).Value;
}

/// <summary>Seeds the document access level lookup (Order 43, every environment).</summary>
public sealed class AccessLevelSeeder : LookupSeederBase<AccessLevel>
{
    public override int Order => 43;

    protected override IReadOnlyList<(int Id, string Desc, string DescAr)> Catalog { get; } = new (int, string, string)[]
    {
        (AccessLevel.ViewId, "View", "عرض"),
        (AccessLevel.DownloadId, "Download", "تنزيل"),
        (AccessLevel.ForwardId, "Forward", "إحالة"),
        (AccessLevel.ManageId, "Manage", "إدارة"),
    };

    protected override AccessLevel BuildItem(int id, string desc, string descAr) =>
        AccessLevel.Create(id, desc, descAr).Value;
}
