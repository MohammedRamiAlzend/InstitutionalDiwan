namespace InstitutionalDiwan.Domain.Common;

/// <summary>
/// Canonical permission codes. Single source of truth shared by the seed data (catalog and role
/// grants), the JWT <c>permission</c> claims, and the server's authorization policies — the three
/// must use identical strings for enforcement to line up.
/// </summary>
public static class Permissions
{
    public const string DocumentView = "DOCUMENT_VIEW";
    public const string DocumentCreate = "DOCUMENT_CREATE";
    public const string DocumentEdit = "DOCUMENT_EDIT";
    public const string DocumentDelete = "DOCUMENT_DELETE";
    public const string DocumentApprove = "DOCUMENT_APPROVE";
    public const string DocumentArchive = "DOCUMENT_ARCHIVE";
    public const string NumberingView = "NUMBERING_VIEW";
    public const string NumberingManage = "NUMBERING_MANAGE";
    public const string DepartmentManage = "DEPARTMENT_MANAGE";
    public const string RoleManage = "ROLE_MANAGE";
    public const string UserManage = "USER_MANAGE";
    /// <summary>Read employee records, their transfer history and their leave ledger.</summary>
    public const string EmployeeView = "EMPLOYEE_VIEW";
    public const string EmployeeManage = "EMPLOYEE_MANAGE";
    public const string AccessGrantManage = "ACCESS_GRANT_MANAGE";
    public const string ReportView = "REPORT_VIEW";
    public const string LookupManage = "LOOKUP_MANAGE";
    public const string AuditView = "AUDIT_VIEW";
    public const string AuditManage = "AUDIT_MANAGE";
    public const string SystemErrorsView = "SYSTEM_ERRORS_VIEW";
    public const string PersonView = "PERSON_VIEW";
    public const string PersonManage = "PERSON_MANAGE";
    /// <summary>Read the records other departments keep on their visits of a document.</summary>
    public const string DepartmentRecordViewAll = "DEPARTMENT_RECORD_VIEW_ALL";
    /// <summary>Correct a department record after it was locked, with a reason.</summary>
    public const string DepartmentRecordCorrect = "DEPARTMENT_RECORD_CORRECT";
    /// <summary>Issue a decision, attach its copy, and cancel a mistaken entry.</summary>
    public const string DecisionManage = "DECISION_MANAGE";
    /// <summary>Use the Drive file module: spaces, folders, files, versions and sharing.</summary>
    public const string DriveUse = "DRIVE_USE";
    /// <summary>Administer Drive: default quotas and file-size limits, any space, permanent trash deletion.</summary>
    public const string DriveManage = "DRIVE_MANAGE";

    /// <summary>Export the institution configuration and provision a new installation from the package.</summary>
    public const string SystemTransferManage = "SYSTEM_TRANSFER_MANAGE";

    /// <summary>Every known permission — used to register one authorization policy per permission.</summary>
    public static readonly IReadOnlyCollection<string> All = new[]
    {
        DocumentView, DocumentCreate, DocumentEdit, DocumentDelete, DocumentApprove, DocumentArchive,
        NumberingView, NumberingManage, DepartmentManage, RoleManage, UserManage,
        EmployeeView, EmployeeManage,
        AccessGrantManage, ReportView, LookupManage, AuditView, AuditManage, SystemErrorsView,
        PersonView, PersonManage, DepartmentRecordViewAll, DepartmentRecordCorrect,
        DecisionManage, DriveUse, DriveManage, SystemTransferManage,
    };
}
