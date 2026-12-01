/**
 * Canonical permission codes — must match the API's
 * `InstitutionalDiwan.Domain/Common/Permissions.cs` exactly (27 codes).
 */
export const Permissions = {
  DocumentView: 'DOCUMENT_VIEW',
  DocumentCreate: 'DOCUMENT_CREATE',
  DocumentEdit: 'DOCUMENT_EDIT',
  DocumentDelete: 'DOCUMENT_DELETE',
  DocumentApprove: 'DOCUMENT_APPROVE',
  DocumentArchive: 'DOCUMENT_ARCHIVE',
  NumberingView: 'NUMBERING_VIEW',
  NumberingManage: 'NUMBERING_MANAGE',
  DepartmentManage: 'DEPARTMENT_MANAGE',
  RoleManage: 'ROLE_MANAGE',
  UserManage: 'USER_MANAGE',
  /** Read employee records, their department history and their leave ledger. */
  EmployeeView: 'EMPLOYEE_VIEW',
  EmployeeManage: 'EMPLOYEE_MANAGE',
  AccessGrantManage: 'ACCESS_GRANT_MANAGE',
  ReportView: 'REPORT_VIEW',
  LookupManage: 'LOOKUP_MANAGE',
  AuditView: 'AUDIT_VIEW',
  AuditManage: 'AUDIT_MANAGE',
  SystemErrorsView: 'SYSTEM_ERRORS_VIEW',
  PersonView: 'PERSON_VIEW',
  PersonManage: 'PERSON_MANAGE',
  /** Read the records other departments keep on their visits of a document. */
  DepartmentRecordViewAll: 'DEPARTMENT_RECORD_VIEW_ALL',
  /** Correct a department record after it was locked, with a reason. */
  DepartmentRecordCorrect: 'DEPARTMENT_RECORD_CORRECT',
  /** Issue a decision, attach its copy, and cancel a mistaken entry. */
  DecisionManage: 'DECISION_MANAGE',
  /** Use the Drive file module: spaces, folders, files, versions and sharing. */
  DriveUse: 'DRIVE_USE',
  /** Administer Drive: default quotas and limits, any space, permanent trash deletion. */
  DriveManage: 'DRIVE_MANAGE',
  /** Export the institution settings package and provision a new installation from it. */
  SystemTransferManage: 'SYSTEM_TRANSFER_MANAGE',
} as const

export type PermissionCode = (typeof Permissions)[keyof typeof Permissions]

export const AllPermissions: readonly PermissionCode[] = Object.values(Permissions)
