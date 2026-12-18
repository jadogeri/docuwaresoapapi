import { apiSlice } from "../apiSlice";
import type {
    LoginRequest,
    AuthResponse,
    ResetPasswordRequest,
    GenericResponse
} from "../../../types/authTypes";

export const authApiSlice = apiSlice.injectEndpoints({
    endpoints: (builder) => ({
        // 1. ADDED: Query to verify cookie session and fetch the logged-in user profile
        currentUser: builder.query<{ user: { id: string; username: string; email: string } }, void>({
            query: () => "/auth/current",
            providesTags: ['Auth'],
        }),

        login: builder.mutation<AuthResponse, LoginRequest>({
            query: (credentials) => ({
                url: "/auth/login",
                method: "POST",
                body: credentials,
            }),
            invalidatesTags: ['Auth'], // Force re-fetching the current user on successful login
        }),

        logout: builder.mutation<GenericResponse, void>({
            query: () => ({
                url: "/auth/logout",
                method: "POST",
            }),
            invalidatesTags: ['Auth'], // Clear cached session data on logout
        }),

        resetPassword: builder.mutation<GenericResponse, ResetPasswordRequest>({
            query: (data) => ({
                url: "/auth/reset",
                method: "PUT",
                body: data,
            }),
        }),
    }),
});

export const {
    useCurrentUserQuery, // Exported query hook for your router files
    useLoginMutation,
    useLogoutMutation,
    useResetPasswordMutation,
} = authApiSlice;
