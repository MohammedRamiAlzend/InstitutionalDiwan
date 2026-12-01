import { useMutation, useQueryClient, type QueryClient } from '@tanstack/react-query'
import { httpClient } from '@/shared/api'
import {
  employeeKeys,
  type EmployeeLeaveResponse,
  type EmployeeResponse,
} from '@/entities/employee'
import type {
  CreateEmployeeRequest,
  RecordEmployeeLeaveRequest,
  TransferEmployeeRequest,
  UpdateEmployeeRequest,
} from '../model/types'

function invalidateEmployees(queryClient: QueryClient, employeeId?: string) {
  void queryClient.invalidateQueries({ queryKey: employeeKeys.lists() })
  if (employeeId) {
    void queryClient.invalidateQueries({ queryKey: employeeKeys.detail(employeeId) })
  }
}

/** `POST /api/employees` — creates an employee attached to a department. */
export function useCreateEmployeeMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (
      request: CreateEmployeeRequest,
    ): Promise<EmployeeResponse> => {
      const { data } = await httpClient.post<EmployeeResponse>('/employees', request)
      return data
    },
    onSuccess: () => invalidateEmployees(queryClient),
  })
}

/** `PUT /api/employees/{id}` — updates details and department. */
export function useUpdateEmployeeMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async ({
      employeeId,
      request,
    }: {
      employeeId: string
      request: UpdateEmployeeRequest
    }): Promise<EmployeeResponse> => {
      const { data } = await httpClient.put<EmployeeResponse>(
        `/employees/${employeeId}`,
        request,
      )
      return data
    },
    onSuccess: (_data, variables) =>
      invalidateEmployees(queryClient, variables.employeeId),
  })
}

/** `POST /api/employees/{id}/transfer` — moves the employee and appends the history line. */
export function useTransferEmployeeMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async ({
      employeeId,
      request,
    }: {
      employeeId: string
      request: TransferEmployeeRequest
    }): Promise<EmployeeResponse> => {
      const { data } = await httpClient.post<EmployeeResponse>(
        `/employees/${employeeId}/transfer`,
        request,
      )
      return data
    },
    onSuccess: (_data, variables) => {
      invalidateEmployees(queryClient, variables.employeeId)
      void queryClient.invalidateQueries({
        queryKey: employeeKeys.transfers(variables.employeeId),
      })
    },
  })
}

function invalidateLeaves(queryClient: QueryClient, employeeId: string) {
  void queryClient.invalidateQueries({
    queryKey: [...employeeKeys.all, 'leaves', employeeId],
  })
  void queryClient.invalidateQueries({
    queryKey: [...employeeKeys.all, 'leave-summary', employeeId],
  })
}

/** `POST /api/employees/{id}/leaves` — records one leave of the employee. */
export function useRecordEmployeeLeaveMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async ({
      employeeId,
      request,
    }: {
      employeeId: string
      request: RecordEmployeeLeaveRequest
    }): Promise<EmployeeLeaveResponse> => {
      const { data } = await httpClient.post<EmployeeLeaveResponse>(
        `/employees/${employeeId}/leaves`,
        request,
      )
      return data
    },
    onSuccess: (_data, variables) => invalidateLeaves(queryClient, variables.employeeId),
  })
}

/** `DELETE /api/employees/{id}/leaves/{leaveId}` — removes one recorded leave. */
export function useDeleteEmployeeLeaveMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async ({
      employeeId,
      leaveId,
    }: {
      employeeId: string
      leaveId: string
    }): Promise<void> => {
      await httpClient.delete(`/employees/${employeeId}/leaves/${leaveId}`)
    },
    onSuccess: (_data, variables) => invalidateLeaves(queryClient, variables.employeeId),
  })
}

/** `DELETE /api/employees/{id}` (deactivate) and `POST /{id}/activate`. */
export function useSetEmployeeActiveMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async ({
      employeeId,
      active,
    }: {
      employeeId: string
      active: boolean
    }): Promise<EmployeeResponse> => {
      const { data } = active
        ? await httpClient.post<EmployeeResponse>(`/employees/${employeeId}/activate`)
        : await httpClient.delete<EmployeeResponse>(`/employees/${employeeId}`)
      return data
    },
    onSuccess: (_data, variables) =>
      invalidateEmployees(queryClient, variables.employeeId),
  })
}
