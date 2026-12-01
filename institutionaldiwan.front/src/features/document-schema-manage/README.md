# `src/features/document-schema-manage — Schema Administration Writes`

> **Status:** Implemented and verified in-browser (dynamic fields plan Phase 2).

## Purpose

Write side of the per-document-type field schemas: define a field, start/delete the single draft, add/edit/remove draft fields and publish. Reads live in `entities/document-schema`.

## Contents

| File | Purpose |
| --- | --- |
| `api/schemaMutations.ts` | One mutation hook per write route; every success invalidates `schemaKeys.all`. |
| `model/schemas.ts` | Zod schemas: `settingsSchemaFor(dataType)` (regex + mandatory Arabic message, max length, number range, options, display order) and `newFieldSchema` (key pattern, type). |
| `model/toRequest.ts` | Maps form strings to the request (blank → omitted) and seeds form defaults from a field. |
| `model/types.ts` | `FieldSettingsRequest`, `CreateFieldRequest`, `AddSchemaFieldRequest`. |
| `ui/FieldSettingsDialog.tsx` | Add (new identity or an existing unused field) or edit a draft field; settings inputs follow the data type; an identity created before a failed add is reused on retry. |
| `ui/SchemaConfirmDialogs.tsx` | `PublishVersionDialog`, `DeleteDraftDialog` and `RemoveFieldDialog` confirmations. |
| `model/transfer.ts` | The portable layout file (`diwan.document-schema`, version 1): `buildTransferFile`, the Zod `parseTransferFile`, `toSettingsRequestFromField` and the download file name. |
| `api/schemaTransfer.ts` | `useImportSchemaFieldsMutation`: replays a layout into a draft — reuses an existing key, creates the identity when missing, then adds or updates the draft field. |
| `ui/SchemaTransfer.tsx` | `SchemaExportButton` (downloads the selected version as JSON) and `SchemaImportButton` (file picker, summary, confirm) with Arabic feedback. |
| `index.ts` | Public barrel. |

## Notes

- Needs `LOOKUP_MANAGE`; the page guards it, the server enforces it.
- `key` and `dataType` are locked after creation; fields are never deleted, only removed from the draft.
- Server errors render as Arabic banners via `toArabicErrorMessage`.
- Export/import is a client-side transfer of a layout between record types: the file carries keys, data types and every setting, never field ids or stored document values. Export works on any version; import only into a draft, and a key already defined with another data type is skipped (a field's type never changes).

## Implementation status

| Item | State |
| --- | --- |
| All writes | ✅ Implemented and verified in-browser (draft, add, edit, remove, publish, delete draft) |
| UI labels migration (ب4) | ✅ Settings/behavior forms, confirm dialogs and Zod messages resolve from the `schema.*` catalog (2026-11-18) |
| Layout export/import (JSON) | ✅ Implemented; `build` and `lint` pass, not yet exercised against the live API (2026-12-01) |

## Change Log

| Date | Author | Change |
| --- | --- | --- |
| 2026-12-01 | Buffy | Added layout transfer: `model/transfer.ts` (the `diwan.document-schema` v1 file, `buildTransferFile`, Zod `parseTransferFile`, `toSettingsRequestFromField`), `api/schemaTransfer.ts` (`useImportSchemaFieldsMutation` reuses keys, creates missing identities, then adds/updates draft fields) and `ui/SchemaTransfer.tsx` (`SchemaExportButton`, `SchemaImportButton`). Export works on any version; import only into a draft and skips keys defined with another data type. |
| 2026-11-18 | Qoder | UI labels Phase 4 (ب4): `FieldSettingsDialog`/`FieldBehaviorSection` titles, fields (`FormField labelKey`), checkboxes, option/source/lookup options (moved inside the component with an overrides subscription, resolving `lookupCatalogMeta.labelKey`), aria and toasts via `t()`/`resolveLabel`/`<Label>`; `SchemaConfirmDialogs` and both Zod schemas via `t()`; `previewField` label via `t()`. Data-driven field text and Latin example placeholders unchanged. |
| 2026-11-10 | Claude | Drafts and new fields follow the selected form (creation form or a department record form). |
| 2026-11-09 | Claude | The `organization-types` lookup source is hidden while `FEATURES.externalOrganizations` is off. |
| 2026-11-09 | Claude | The external organizations option source is hidden while `FEATURES.externalOrganizations` is off. |
| 2026-11-08 | Claude | Field settings gained `FieldBehaviorSection` (default, read-only, hints, limits, condition, table use, layout) and the option source for select and multi-select fields. |
| 2026-11-03 | Claude | Fixed the edit dialog opening empty: the editor now mounts it per target field. |
| 2026-11-03 | Claude | Implemented per plan `plans/document-dynamic-fields-frontend.md`. |
