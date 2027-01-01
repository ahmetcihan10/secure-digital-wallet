export type UserRole = 'User' | 'Admin';

export type CurrencyCode = 'TRY' | 'USD' | 'EUR';

export type WalletStatus = 'Active' | 'Frozen' | 'Closed';

export interface RegisterRequest {
  email: string;
  password: string;
  fullName: string;
}

export interface RegisterResponse {
  userId: string;
  email: string;
  fullName: string;
  role: UserRole;
  createdAt: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RefreshRequest {
  refreshToken: string;
}

export interface AuthTokenResponse {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
  userId: string;
  email: string;
  fullName: string;
  role: UserRole;
}

export interface AuthUser {
  userId: string;
  email: string;
  fullName: string;
  role: UserRole;
}

export interface CreateWalletRequest {
  currency: CurrencyCode;
}

export interface WalletResponse {
  id: string;
  userId: string;
  walletNumber: string;
  currency: CurrencyCode;
  balance: number;
  status: WalletStatus;
  isSystemWallet: boolean;
  createdAt: string;
  updatedAt: string | null;
}

export interface ProblemDetails {
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  correlationId?: string;
  timestamp?: string;
  errors?: Record<string, string[]>;
}

export interface ParsedApiError {
  status?: number;
  title: string;
  message: string;
  correlationId?: string;
  retryAfterSeconds?: number;
  fieldErrors: Record<string, string[]>;
}
