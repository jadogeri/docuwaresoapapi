export interface RtkQueryApiError {
    data: {
        message?: string;
    };
}

export function getErrorMessage(error: unknown, defaultMessage: string = 'An unexpected error occurred.'): string {
    // Check if it matches the RTK Query error payload structure
    if (
        typeof error === 'object' &&
        error !== null &&
        'data' in error &&
        typeof (error as any).data === 'object'
    ) {
        return (error as RtkQueryApiError).data.message || defaultMessage;
    }

    // Check if it is a standard runtime JS Error object
    if (error instanceof Error) {
        return error.message;
    }

    return defaultMessage;
}
