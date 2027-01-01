import { apiClient } from './client';
import type {
  AuthTokenResponse,
  LoginRequest,
  RefreshRequest,
  RegisterRequest,
  RegisterResponse,
} from '../types/api';

export const authApi = {
  async register(payload: RegisterRequest): Promise<RegisterResponse> {
    const { data } = await apiClient.post<RegisterResponse>('/auth/register', payload);
    return data;
  },

  async login(payload: LoginRequest): Promise<AuthTokenResponse> {
    const { data } = await apiClient.post<AuthTokenResponse>('/auth/login', payload);
    return data;
  },

  async refresh(payload: RefreshRequest): Promise<AuthTokenResponse> {
    const { data } = await apiClient.post<AuthTokenResponse>('/auth/refresh', payload);
    return data;
  },

  async revoke(): Promise<void> {
    await apiClient.post('/auth/revoke');
  },
};
