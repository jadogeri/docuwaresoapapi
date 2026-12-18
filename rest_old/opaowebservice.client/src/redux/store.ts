import { configureStore } from "@reduxjs/toolkit";
import { setupListeners } from "@reduxjs/toolkit/query/react";
import { apiSlice } from "./api/apiSlice";

export const store = configureStore({
    reducer: {
        // Register the single, central API slice reducer
        [apiSlice.reducerPath]: apiSlice.reducer,
    },
    // Add the central apiSlice middleware
    middleware: (getDefaultMiddleware) =>
        getDefaultMiddleware().concat(apiSlice.middleware),
    // CORRECTED: import.meta.env.DEV evaluates directly to true in dev and false in prod
    devTools: import.meta.env.DEV,
});

// Enable automatic refetch behaviors (refetchOnFocus, refetchOnReconnect)
setupListeners(store.dispatch);

// Derive and export types for your React hooks
export type RootState = ReturnType<typeof store.getState>;
export type AppDispatch = typeof store.dispatch;
