import { createApi, fetchBaseQuery } from '@reduxjs/toolkit/query/react';

export const apiSlice = createApi({
  reducerPath: 'api',
  baseQuery: fetchBaseQuery({
    baseUrl: '/api/v1',
    credentials: 'include',
    prepareHeaders: (headers) => {
      const storedToken = sessionStorage.getItem('opao_bearer_token');
      if (storedToken) {
        headers.set('Authorization', `Bearer ${storedToken}`);
      }
      return headers;
    },
  }),
  tagTypes: ['Auth', 'Users', 'Roles', 'Logs', 'Audit'],
  endpoints: () => ({}),
});
