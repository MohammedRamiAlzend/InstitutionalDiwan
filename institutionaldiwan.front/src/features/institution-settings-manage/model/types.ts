/** `PUT /api/institution-settings` payload; empty optional text is sent as `null`. */
export interface UpdateInstitutionSettingsRequest {
  institutionNameAr: string
  numberingModeId: number
  numberingResetPolicyId: number
  centralDiwanDepartmentId: string
  institutionNameEn: string | null
  logoPath: string | null
  defaultTimezone: string | null
  responsibleEmployeeId: string | null
  /** Required only when the Central Diwan department changes. */
  centralDiwanTransferReason: string | null
  /** The archive diwan; `null` clears it, so the field is always sent. */
  archiveDiwanDepartmentId: string | null
  /** `false` reserves document creation to the Central Diwan. */
  otherDiwansMayCreateDocuments: boolean
  /** `false` lets movements between two ordinary departments bypass the Central Diwan. */
  requireCentralDiwanRouting: boolean
  /** Default paid annual-leave entitlement in days; at least 15. */
  defaultAnnualPaidLeaveDays: number
}
