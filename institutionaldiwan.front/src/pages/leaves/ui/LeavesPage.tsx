import { RequirePermission } from '@/features/auth'
import { Permissions } from '@/shared/config'
import { PageHeader } from '@/shared/ui'
import { LeavesTable } from '@/widgets/leaves-table'

/** `/leaves` — every employee's recorded leaves, filtered by year, department, type and pay. */
export function LeavesPage() {
  return (
    <RequirePermission permission={Permissions.EmployeeView}>
      <div className="flex flex-col gap-6">
        <PageHeader
          titleKey="page.leaves.title"
          descriptionKey="page.leaves.description"
        />
        <LeavesTable />
      </div>
    </RequirePermission>
  )
}
