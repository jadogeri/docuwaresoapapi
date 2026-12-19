interface ApiErrorShape {
  data?: {
    message?: string;
    detail?: string;
    title?: string;
    errors?: Record<string, string[]>;
  };
  error?: string;
  message?: string;
}

export function getErrorMessage(err: unknown, fallback = 'An unexpected error occurred.'): string {
  if (!err || typeof err !== 'object') return fallback;
  const apiErr = err as ApiErrorShape;

  if (apiErr.data?.message) return apiErr.data.message;
  if (apiErr.data?.detail) return apiErr.data.detail;
  if (apiErr.data?.errors) {
    const firstKey = Object.keys(apiErr.data.errors)[0];
    if (firstKey && apiErr.data.errors[firstKey]?.length > 0) {
      return apiErr.data.errors[firstKey][0];
    }
  }
  if (apiErr.data?.title) return apiErr.data.title;
  if (apiErr.error) return apiErr.error;
  if (apiErr.message) return apiErr.message;
  return fallback;
}
