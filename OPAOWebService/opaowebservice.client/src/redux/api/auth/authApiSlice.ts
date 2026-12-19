import { apiSlice } from '../apiSlice';
import type {
  AuthResponse,
  AuthenticateRequest,
  AuthenticateResponse,
  ChangePasswordRequest,
  GenericResponse,
  LoginRequest,
  ResetPasswordRequest,
} from '../../../types/models';

export const authApiSlice = apiSlice.injectEndpoints({
  endpoints: (builder) => ({
    login: builder.mutation<AuthResponse, LoginRequest>({
      query: (credentials) => ({
        url: '/auth/login',
        method: 'POST',
        body: credentials,
      }),
      invalidatesTags: ['Auth'],
    }),
    authenticate: builder.mutation<AuthenticateResponse, AuthenticateRequest>({
      query: (credentials) => ({
        url: '/auth/authenticate',
        method: 'POST',
        body: credentials,
      }),
    }),
    resetPassword: builder.mutation<GenericResponse, ResetPasswordRequest>({
      query: (payload) => ({
        url: '/auth/reset',
        method: 'PUT',
        body: payload,
      }),
    }),
    changePassword: builder.mutation<GenericResponse, ChangePasswordRequest>({
      query: (payload) => ({
        url: '/auth/change-password',
        method: 'PUT',
        body: payload,
      }),
    }),
    currentUser: builder.query<AuthResponse, void>({
      query: () => '/auth/current',
      providesTags: ['Auth'],
    }),
    logout: builder.mutation<GenericResponse, void>({
      query: () => ({
        url: '/auth/logout',
        method: 'POST',
      }),
      invalidatesTags: ['Auth'],
    }),
  }),
});

export const {
  useLoginMutation,
  useAuthenticateMutation,
  useResetPasswordMutation,
  useChangePasswordMutation,
  useCurrentUserQuery,
  useLogoutMutation,
} = authApiSlice;
