/** `InstitutionSettingResponse` from `/api/institution-settings` (camelCase JSON). */
export interface InstitutionSettingResponse {
  settingId: string
  institutionNameAr: string
  institutionNameEn: string | null
  logoPath: string | null
  /** When the uploaded logo last changed; `null` while there is none. */
  logoUpdatedAt: string | null
  numberingModeId: number
  numberingResetPolicyId: number
  defaultTimezone: string
  centralDiwanDepartmentId: string | null
  /** The department that keeps archived files; null while archiving stays with the owning department. */
  archiveDiwanDepartmentId: string | null
  otherDiwansMayCreateDocuments: boolean
  /** When true, movements between two ordinary departments must pass through the Central Diwan. */
  requireCentralDiwanRouting: boolean
  /** Institution-wide paid annual-leave entitlement, never below 15 days. */
  defaultAnnualPaidLeaveDays: number
  responsibleEmployeeId: string | null
  updatedAt: string
}
