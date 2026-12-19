import { apiSlice } from '../apiSlice';
import type {
  AdminResetPasswordRequest,
  AuditLogEntry,
  CreateRoleRequest,
  CreateUserRequest,
  GenericResponse,
  LogEntry,
  Role,
  SystemStatus,
  User,
} from '../../../types/models';

export const adminApiSlice = apiSlice.injectEndpoints({
  endpoints: (builder) => ({
    getUsers: builder.query<User[], void>({
      query: () => '/users',
      providesTags: ['Users'],
    }),
    createUser: builder.mutation<User, CreateUserRequest>({
      query: (body) => ({
        url: '/users',
        method: 'POST',
        body,
      }),
      invalidatesTags: ['Users', 'Audit'],
    }),
    deleteUser: builder.mutation<GenericResponse, number>({
      query: (id) => ({
        url: `/users/${id}`,
        method: 'DELETE',
      }),
      invalidatesTags: ['Users', 'Audit'],
    }),
    updateUserStatus: builder.mutation<GenericResponse, { id: number; isActive: boolean }>({
      query: ({ id, isActive }) => ({
        url: `/users/${id}/status`,
        method: 'PATCH',
        body: { isActive },
      }),
      invalidatesTags: ['Users', 'Audit'],
    }),
    adminResetPassword: builder.mutation<GenericResponse, { id: number; body: AdminResetPasswordRequest }>({
      query: ({ id, body }) => ({
        url: `/users/${id}/reset-password`,
        method: 'POST',
        body,
      }),
      invalidatesTags: ['Users', 'Audit'],
    }),
    assignUserRole: builder.mutation<GenericResponse, { id: number; role: string }>({
      query: ({ id, role }) => ({
        url: `/users/${id}/role`,
        method: 'PUT',
        body: { role },
      }),
      invalidatesTags: ['Users', 'Audit'],
    }),
    getRoles: builder.query<Role[], void>({
      query: () => '/roles',
      providesTags: ['Roles'],
    }),
    createRole: builder.mutation<Role, CreateRoleRequest>({
      query: (body) => ({
        url: '/roles',
        method: 'POST',
        body,
      }),
      invalidatesTags: ['Roles', 'Audit'],
    }),
    deleteRole: builder.mutation<GenericResponse, number>({
      query: (id) => ({
        url: `/roles/${id}`,
        method: 'DELETE',
      }),
      invalidatesTags: ['Roles', 'Audit'],
    }),
    getLogs: builder.query<LogEntry[], void>({
      query: () => '/log/LogEntries',
      providesTags: ['Logs'],
    }),
    getAuditLogs: builder.query<AuditLogEntry[], number | void>({
      query: (limit = 200) => `/audit?limit=${limit}`,
      providesTags: ['Audit'],
    }),
    getSystemStatus: builder.query<SystemStatus, void>({
      query: () => '/system/status',
    }),
  }),
});

export const {
  useGetUsersQuery,
  useCreateUserMutation,
  useDeleteUserMutation,
  useUpdateUserStatusMutation,
  useAdminResetPasswordMutation,
  useAssignUserRoleMutation,
  useGetRolesQuery,
  useCreateRoleMutation,
  useDeleteRoleMutation,
  useGetLogsQuery,
  useGetAuditLogsQuery,
  useGetSystemStatusQuery,
} = adminApiSlice;
