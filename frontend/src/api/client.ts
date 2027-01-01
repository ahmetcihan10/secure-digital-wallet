import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios';
import type { AuthTokenResponse } from '../types/api';
import {
  clearAuthSession,
  getAccessToken,
  getRefreshToken,
  notifySessionExpired,
  saveAuthSession,
} from '../utils/authStorage';

interface RetryableRequestConfig extends InternalAxiosRequestConfig {
  _retry?: boolean;
}

function generateCorrelationId(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }

  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (char) => {
    const random = Math.floor(Math.random() * 16);
    const value = char === 'x' ? random : (random & 0x3) | 0x8;
    return value.toString(16);
  });
}

const AUTH_BYPASS_PATHS = ['/auth/login', '/auth/register', '/auth/refresh'];

let isRefreshing = false;
let pendingQueue: Array<{
  resolve: (token: string) => void;
  reject: (reason: unknown) => void;
}> = [];

function flushQueue(error: unknown, newToken: string | null): void {
  for (const item of pendingQueue) {
    if (error || !newToken) {
      item.reject(error);
    } else {
      item.resolve(newToken);
    }
  }
  pendingQueue = [];
}

function redirectToLogin(): void {
  clearAuthSession();
  notifySessionExpired();
  if (window.location.pathname !== '/login') {
    window.location.assign('/login');
  }
}

export const apiClient = axios.create({
  baseURL: '/api/v1',
  headers: {
    'Content-Type': 'application/json',
  },
});

apiClient.interceptors.request.use((config) => {
  config.headers = config.headers ?? {};
  config.headers['X-Correlation-ID'] = generateCorrelationId();

  const token = getAccessToken();
  if (token && !config.headers.Authorization) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const originalRequest = error.config as RetryableRequestConfig | undefined;
    const status = error.response?.status;
    const requestUrl = originalRequest?.url ?? '';

    const isAuthBypass = AUTH_BYPASS_PATHS.some((path) => requestUrl.includes(path));

    if (status !== 401 || !originalRequest || originalRequest._retry || isAuthBypass) {
      return Promise.reject(error);
    }

    const currentRefreshToken = getRefreshToken();
    if (!currentRefreshToken) {
      redirectToLogin();
      return Promise.reject(error);
    }

    if (isRefreshing) {
      return new Promise<string>((resolve, reject) => {
        pendingQueue.push({ resolve, reject });
      }).then((newToken) => {
        originalRequest.headers.Authorization = `Bearer ${newToken}`;
        return apiClient(originalRequest);
      });
    }

    originalRequest._retry = true;
    isRefreshing = true;

    try {
      const { data } = await axios.post<AuthTokenResponse>(
        '/api/v1/auth/refresh',
        { refreshToken: currentRefreshToken },
        {
          headers: {
            'Content-Type': 'application/json',
            'X-Correlation-ID': generateCorrelationId(),
          },
        },
      );

      saveAuthSession(data);
      flushQueue(null, data.accessToken);

      originalRequest.headers.Authorization = `Bearer ${data.accessToken}`;
      return apiClient(originalRequest);
    } catch (refreshError) {
      flushQueue(refreshError, null);
      redirectToLogin();
      return Promise.reject(refreshError);
    } finally {
      isRefreshing = false;
    }
  },
);
