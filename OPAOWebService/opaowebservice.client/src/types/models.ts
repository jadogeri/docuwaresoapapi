export interface User {
  id: string;
  username: string;
  email: string;
  role: string;
  isActive: boolean;
  mustChangePassword: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface Role {
  id: number;
  name: string;
  description: string;
  permissions: string;
  isSystem: boolean;
  createdAt: string;
}

export interface AuthResponse {
  user: User;
  token?: string;
}

export interface GenericResponse {
  success: boolean;
  message: string;
}

export interface LoginRequest {
  email: string;
  password: string;
  rememberMe: boolean;
}

export interface AuthenticateRequest {
  email: string;
  password: string;
}

export interface AuthenticateResponse {
  token: string;
  token_type: string;
  expires_in: number;
  role: string;
  email: string;
}

export interface ResetPasswordRequest {
  email: string;
  oldSecurityKey: string;
  newPassword: string;
  newSecurityKey: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
  newSecurityKey?: string;
}

export interface CreateUserRequest {
  email: string;
  username?: string;
  password: string;
  securityKey: string;
  role: string;
}

export interface AdminResetPasswordRequest {
  newPassword: string;
  newSecurityKey?: string;
  mustChangePassword: boolean;
}

export interface CreateRoleRequest {
  name: string;
  description: string;
  permissions: string;
}

export interface LogEntry {
  datetime: string;
  level: string;
  tier: string;
  parcelId?: string;
  message?: string;
  exception?: string;
  traceId?: string;
}

export interface AuditLogEntry {
  id: number;
  actor: string;
  timestamp: string;
  action: string;
  parcelId?: string;
  taxYear?: number;
  revisedLand?: number;
  revisedBldg?: number;
  revisedTot?: number;
  transactionId?: string;
  status: string;
  message: string;
  traceId?: string;
}

export interface HealthCheckEntry {
  name: string;
  status: string;
  description?: string;
  durationMs: number;
}

export interface HealthReport {
  status: string;
  totalDurationMs: number;
  checks: HealthCheckEntry[];
}

export interface SystemStatus {
  service: string;
  version: string;
  environment: string;
  utcTime: string;
  traceId: string;
}

export interface RealtimeNotification {
  id: number;
  actor: string;
  action: string;
  parcelId?: string;
  status: string;
  message: string;
  timestamp: string;
  traceId?: string;
}
