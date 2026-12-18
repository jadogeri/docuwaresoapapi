export interface LoginRequest {
    email: string;
    password?: string;
    rememberMe: boolean
}

export interface AuthResponse {
    user: {
        id: string;
        username: string;
        email: string;
    };
    // Note: No accessToken string here, as it is handled silently by HttpOnly cookies
}

export interface ResetPasswordRequest {
    email: string;
    newPassword?: string;
    oldSecurityKey: string; // Added securityKey requirement
    newSecurityKey: string; // Added securityKey requirement

}

export interface GenericResponse {
    success: boolean;
    message: string;
}