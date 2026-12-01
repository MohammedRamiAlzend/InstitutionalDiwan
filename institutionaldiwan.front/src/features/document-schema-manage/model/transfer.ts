import { z } from 'zod'
import {
  FIELD_DATA_TYPE,
  FIELD_LIMITS,
  FIELD_OPTION_SOURCE,
  type FieldBehavior,
  type FieldDataType,
  type FieldOption,
  type SchemaVersionResponse,
} from '@/entities/document-schema'
import type { LabelKey } from '@/shared/config'
import type { FieldSettingsRequest } from './types'

/** Marker of a layout file this app wrote, so a stray JSON is refused with one clear message. */
export const SCHEMA_TRANSFER_FORMAT = 'diwan.document-schema'
export const SCHEMA_TRANSFER_VERSION = 1

/** One field of a layout file: its identity plus every setting the editor can configure. */
export interface SchemaTransferField {
  key: string
  dataType: FieldDataType
  labelAr: string
  isRequired: boolean
  displayOrder: number
  regexPattern: string | null
  regexErrorMessageAr: string | null
  minNumber: number | null
  maxNumber: number | null
  maxLength: number | null
  options: FieldOption[]
  behavior: FieldBehavior
}

/** The JSON document «تصدير JSON» writes and «استيراد JSON» reads. */
export interface SchemaTransferFile {
  format: typeof SCHEMA_TRANSFER_FORMAT
  version: number
  documentTypeId: number
  documentTypeNameAr: string | null
  sourceVersionNumber: number
  exportedAt: string
  fields: SchemaTransferField[]
}

const KEY_PATTERN = /^[a-z][a-z0-9_]*$/
const DATA_TYPES = new Set<number>(Object.values(FIELD_DATA_TYPE))

const optionSchema = z.object({
  key: z.string().trim().min(1).max(FIELD_LIMITS.maxKeyLength),
  labelAr: z.string().trim().min(1).max(FIELD_LIMITS.maxLabelLength),
})

const behaviorSchema = z.object({
  defaultValue: z.string().nullable().default(null),
  isReadOnly: z.boolean().default(false),
  isFilterable: z.boolean().default(false),
  showInTable: z.boolean().default(false),
  placeholderAr: z.string().nullable().default(null),
  helpTextAr: z.string().nullable().default(null),
  minLength: z.number().nullable().default(null),
  minDate: z.string().nullable().default(null),
  maxDate: z.string().nullable().default(null),
  visibleWhenFieldKey: z.string().nullable().default(null),
  visibleWhenValue: z.string().nullable().default(null),
  isHalfWidth: z.boolean().default(false),
  sectionTitleAr: z.string().nullable().default(null),
  optionSource: z.number().int().default(FIELD_OPTION_SOURCE.Static),
  lookupCatalog: z.string().nullable().default(null),
})

const fieldSchema = z.object({
  key: z
    .string()
    .trim()
    .max(FIELD_LIMITS.maxKeyLength)
    .regex(KEY_PATTERN),
  dataType: z.number().int().refine((value) => DATA_TYPES.has(value)),
  labelAr: z.string().trim().min(1).max(FIELD_LIMITS.maxLabelLength),
  isRequired: z.boolean().default(false),
  displayOrder: z.number().int().min(0).max(9999),
  regexPattern: z.string().nullable().default(null),
  regexErrorMessageAr: z.string().nullable().default(null),
  minNumber: z.number().nullable().default(null),
  maxNumber: z.number().nullable().default(null),
  maxLength: z.number().nullable().default(null),
  options: z.array(optionSchema).default([]),
  behavior: behaviorSchema,
})

const fileSchema = z.object({
  format: z.literal(SCHEMA_TRANSFER_FORMAT),
  version: z.number().int().min(1).max(SCHEMA_TRANSFER_VERSION),
  documentTypeId: z.number().int(),
  documentTypeNameAr: z.string().nullable().default(null),
  sourceVersionNumber: z.number().int(),
  exportedAt: z.string(),
  fields: z.array(fieldSchema).default([]),
})

/** The version's fields as a portable layout; the employee-independent part of a form. */
export function buildTransferFile(
  version: SchemaVersionResponse,
  documentTypeNameAr: string | null,
): SchemaTransferFile {
  return {
    format: SCHEMA_TRANSFER_FORMAT,
    version: SCHEMA_TRANSFER_VERSION,
    documentTypeId: version.documentTypeId,
    documentTypeNameAr,
    sourceVersionNumber: version.versionNumber,
    exportedAt: new Date().toISOString(),
    fields: version.fields.map((field) => ({
      key: field.key,
      dataType: field.dataType,
      labelAr: field.labelAr,
      isRequired: field.isRequired,
      displayOrder: field.displayOrder,
      regexPattern: field.regexPattern,
      regexErrorMessageAr: field.regexErrorMessageAr,
      minNumber: field.minNumber,
      maxNumber: field.maxNumber,
      maxLength: field.maxLength,
      options: field.options.map((option) => ({ key: option.key, labelAr: option.labelAr })),
      behavior: { ...field.behavior },
    })),
  }
}

/** Parses a picked file; anything that is not one of our layouts fails with a message key. */
export function parseTransferFile(
  text: string,
): { ok: true; file: SchemaTransferFile } | { ok: false; errorKey: LabelKey } {
  let raw: unknown
  try {
    raw = JSON.parse(text)
  } catch {
    return { ok: false, errorKey: 'schema.transfer.error-format' }
  }

  const parsed = fileSchema.safeParse(raw)
  if (!parsed.success) return { ok: false, errorKey: 'schema.transfer.error-format' }
  if (parsed.data.fields.length === 0) {
    return { ok: false, errorKey: 'schema.transfer.error-empty' }
  }

  return {
    ok: true,
    file: { ...(parsed.data as SchemaTransferFile), fields: parsed.data.fields as SchemaTransferField[] },
  }
}

/** The write body of one exported field, matching what the settings dialog sends. */
export function toSettingsRequestFromField(field: SchemaTransferField): FieldSettingsRequest {
  const isChoice =
    field.dataType === FIELD_DATA_TYPE.Select || field.dataType === FIELD_DATA_TYPE.MultiSelect
  const isStatic =
    !isChoice || field.behavior.optionSource === FIELD_OPTION_SOURCE.Static

  const request: FieldSettingsRequest = {
    labelAr: field.labelAr,
    isRequired: field.isRequired,
    displayOrder: field.displayOrder,
    behavior: { ...field.behavior },
  }

  if (field.regexPattern) {
    request.regexPattern = field.regexPattern
    request.regexErrorMessageAr = field.regexErrorMessageAr ?? ''
  }
  if (field.maxLength !== null) request.maxLength = field.maxLength
  if (field.minNumber !== null) request.minNumber = field.minNumber
  if (field.maxNumber !== null) request.maxNumber = field.maxNumber
  if (isChoice && isStatic) {
    request.options = field.options.map((option) => ({ key: option.key, labelAr: option.labelAr }))
  }

  return request
}

/** `schema-<type>-v<version>.json`; ASCII only so the download name is safe everywhere. */
export function transferFileName(file: SchemaTransferFile): string {
  return `schema-${file.documentTypeId}-v${file.sourceVersionNumber}.json`
}
