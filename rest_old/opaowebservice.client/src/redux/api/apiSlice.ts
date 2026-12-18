import { fetchBaseQuery, createApi } from "@reduxjs/toolkit/query/react";

const baseQuery = fetchBaseQuery({
    // 1. Use the relative path handled by your Vite proxy
    baseUrl: '/api',
    prepareHeaders: (headers) => {
        // 2. Setting Content-Type ensures your ASP.NET Core controllers parse JSON bodies correctly
        headers.set('Content-Type', 'application/json');
        return headers;
    },
    // 3. MANDATORY: Forces the browser to send HttpOnly cookies with every request
    credentials: 'include',
});

export const apiSlice = createApi({
    reducerPath: "api",
    baseQuery,
    refetchOnFocus: true,
    invalidationBehavior: "immediately",
    refetchOnMountOrArgChange: true,
    endpoints: () => ({}),
    tagTypes: ['Auth'],
    refetchOnReconnect: true,
});
