import { useState, type ChangeEvent } from 'react'
import { FileDown, FileUp } from 'lucide-react'
import { toast } from 'sonner'
import {
  SCHEMA_STATUS,
  type DocumentFieldResponse,
  type SchemaVersionResponse,
} from '@/entities/document-schema'
import { toArabicErrorMessage } from '@/shared/api'
import type { LabelKey } from '@/shared/config'
import { saveBlobAsFile, t } from '@/shared/lib'
import { Button, Dialog, FormField, Input, Label } from '@/shared/ui'
import { useImportSchemaFieldsMutation } from '../api/schemaTransfer'
import {
  buildTransferFile,
  parseTransferFile,
  transferFileName,
  type SchemaTransferFile,
} from '../model/transfer'

interface ExportProps {
  version: SchemaVersionResponse | null
  documentTypeNameAr: string | null
}

/** «تصدير JSON» — writes the selected version's layout so it can seed another record type. */
export function SchemaExportButton({ version, documentTypeNameAr }: ExportProps) {
  const onExport = () => {
    if (!version) return
    const file = buildTransferFile(version, documentTypeNameAr)
    if (file.fields.length === 0) {
      toast.error(t('schema.transfer.export-empty'))
      return
    }

    const blob = new Blob([JSON.stringify(file, null, 2)], { type: 'application/json' })
    saveBlobAsFile(blob, transferFileName(file))
    toast.success(t('schema.transfer.toast-exported', { count: file.fields.length }))
  }

  return (
    <Button
      type="button"
      size="sm"
      variant="outline"
      disabled={!version}
      title={t('schema.transfer.export-title')}
      onClick={onExport}
    >
      <FileDown className="size-4" aria-hidden />
      <Label k="schema.transfer.export" />
    </Button>
  )
}

interface ImportProps {
  /** The draft the layout is applied to; null disables the action. */
  version: SchemaVersionResponse | null
  documentTypeNameAr: string | null
  /** The form's Arabic name, shown next to the type so the target is unmistakable. */
  formLabel: string
  definedFields: readonly DocumentFieldResponse[]
}

/**
 * «استيراد JSON» — reads a layout exported from any schema and replays it into the selected draft:
 * missing fields are created and added, fields the draft already has keep their identity and take
 * the file's settings. Published versions stay frozen, so the action needs a draft.
 */
export function SchemaImportButton({
  version,
  documentTypeNameAr,
  formLabel,
  definedFields,
}: ImportProps) {
  const [open, setOpen] = useState(false)
  const [file, setFile] = useState<SchemaTransferFile | null>(null)
  const [errorKey, setErrorKey] = useState<LabelKey | null>(null)
  const importMutation = useImportSchemaFieldsMutation()

  const isDraft = version?.status === SCHEMA_STATUS.Draft

  const close = () => {
    setOpen(false)
    setFile(null)
    setErrorKey(null)
    importMutation.reset()
  }

  const onPick = async (event: ChangeEvent<HTMLInputElement>) => {
    const picked = event.target.files?.[0]
    // Let the same file be picked again after a failed attempt.
    event.target.value = ''
    if (!picked) return

    setFile(null)
    setErrorKey(null)
    importMutation.reset()
    try {
      const parsed = parseTransferFile(await picked.text())
      if (!parsed.ok) {
        setErrorKey(parsed.errorKey)
        return
      }
      setFile(parsed.file)
    } catch {
      setErrorKey('schema.transfer.error-read')
    }
  }

  const runImport = () => {
    if (!version || !file) return
    importMutation.mutate(
      {
        fields: file.fields,
        schemaVersionId: version.schemaVersionId,
        documentTypeId: version.documentTypeId,
        departmentId: version.departmentId ?? null,
        versionFields: version.fields,
        definedFields,
      },
      {
        onSuccess: (result) => {
          toast.success(
            t('schema.transfer.toast-updated', {
              imported: result.imported,
              updated: result.updated,
            }),
          )
          if (result.skipped.length > 0) {
            toast.warning(t('schema.transfer.skipped', { keys: result.skipped.join(', ') }))
          }
          close()
        },
      },
    )
  }

  return (
    <>
      <Button
        type="button"
        size="sm"
        variant="outline"
        disabled={!isDraft}
        title={t('schema.transfer.import-title')}
        onClick={() => setOpen(true)}
      >
        <FileUp className="size-4" aria-hidden />
        <Label k="schema.transfer.import" />
      </Button>

      <Dialog
        open={open}
        onOpenChange={(next) => {
          if (importMutation.isPending) return
          if (!next) close()
        }}
        title={t('schema.transfer.dialog-title')}
        description={t('schema.transfer.dialog-description')}
        footer={
          <>
            <Button type="button" variant="outline" onClick={close} disabled={importMutation.isPending}>
              <Label k="schema.action.back" />
            </Button>
            <Button
              type="button"
              loading={importMutation.isPending}
              disabled={!file}
              onClick={runImport}
            >
              <Label k="schema.transfer.confirm" />
            </Button>
          </>
        }
      >
        <div className="flex flex-col gap-4">
          <p className="rounded-lg bg-surface-muted px-3 py-2 text-sm text-foreground">
            <span className="font-medium">{t('schema.transfer.target')}: </span>
            {documentTypeNameAr ?? t('schema.transfer.unknown-type')} — {formLabel}
          </p>

          <FormField labelKey="schema.transfer.file" required>
            <Input
              type="file"
              accept="application/json,.json"
              aria-label={t('schema.transfer.file-aria')}
              onChange={(event) => void onPick(event)}
            />
          </FormField>

          {file && (
            <p className="text-sm text-foreground">
              {t('schema.transfer.summary', {
                count: file.fields.length,
                type: file.documentTypeNameAr ?? t('schema.transfer.unknown-type'),
                version: file.sourceVersionNumber,
              })}
            </p>
          )}

          {errorKey && (
            <p role="alert" className="rounded-lg bg-danger/10 px-3 py-2 text-sm text-danger">
              {t(errorKey)}
            </p>
          )}

          {importMutation.error && (
            <p role="alert" className="rounded-lg bg-danger/10 px-3 py-2 text-sm text-danger">
              {toArabicErrorMessage(importMutation.error)}
            </p>
          )}
        </div>
      </Dialog>
    </>
  )
}
