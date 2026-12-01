import { useMutation, useQueryClient } from '@tanstack/react-query'
import {
  schemaKeys,
  type DocumentFieldResponse,
  type FieldDataType,
  type SchemaFieldResponse,
} from '@/entities/document-schema'
import { httpClient } from '@/shared/api'
import type { SchemaTransferField } from '../model/transfer'
import { toSettingsRequestFromField } from '../model/transfer'
import type { AddSchemaFieldRequest } from '../model/types'

/** What a draft already knows, so the import creates only what is missing. */
export interface ImportSchemaFieldsTarget {
  schemaVersionId: string
  documentTypeId: number
  departmentId?: string | null
  /** Fields already in the draft, by `documentFieldId`. */
  versionFields: readonly SchemaFieldResponse[]
  /** Every field identity defined for the form, so an existing key is reused, never redefined. */
  definedFields: readonly DocumentFieldResponse[]
}

export interface ImportSchemaFieldsArgs extends ImportSchemaFieldsTarget {
  fields: readonly SchemaTransferField[]
}

export interface ImportSchemaFieldsResult {
  /** Fields newly added to the draft. */
  imported: number
  /** Fields already in the draft whose settings were replaced by the file's. */
  updated: number
  /** Keys already defined with another data type; a field's type never changes. */
  skipped: string[]
}

/**
 * Replays an exported layout into one draft: each key is reused when the form already defines it,
 * otherwise its identity is created first (the API needs a field id before settings can be added),
 * then the settings are added to the draft or replace the ones it already had.
 */
export function useImportSchemaFieldsMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async ({
      fields,
      schemaVersionId,
      documentTypeId,
      departmentId,
      versionFields,
      definedFields,
    }: ImportSchemaFieldsArgs): Promise<ImportSchemaFieldsResult> => {
      const byKey = new Map(definedFields.map((field) => [field.key, field]))
      const inDraft = new Set(versionFields.map((field) => field.documentFieldId))

      let imported = 0
      let updated = 0
      const skipped: string[] = []

      for (const field of fields) {
        let identity = byKey.get(field.key)
        if (identity && identity.dataType !== field.dataType) {
          skipped.push(field.key)
          continue
        }

        if (!identity) {
          const { data } = await httpClient.post<DocumentFieldResponse>(
            `/document-types/${documentTypeId}/fields`,
            {
              key: field.key,
              dataType: field.dataType as FieldDataType,
              ...(departmentId ? { departmentId } : {}),
            },
          )
          identity = data
          byKey.set(identity.key, identity)
        }

        const settings = toSettingsRequestFromField(field)

        if (inDraft.has(identity.documentFieldId)) {
          await httpClient.put(
            `/schema-versions/${schemaVersionId}/fields/${identity.documentFieldId}`,
            settings,
          )
          updated += 1
        } else {
          const request: AddSchemaFieldRequest = {
            documentFieldId: identity.documentFieldId,
            settings,
          }
          await httpClient.post(`/schema-versions/${schemaVersionId}/fields`, request)
          inDraft.add(identity.documentFieldId)
          imported += 1
        }
      }

      return { imported, updated, skipped }
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: schemaKeys.all }),
  })
}
