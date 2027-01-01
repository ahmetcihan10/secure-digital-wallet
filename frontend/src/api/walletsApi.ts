import { apiClient } from './client';
import type { CreateWalletRequest, WalletResponse } from '../types/api';

export const walletsApi = {
  async createWallet(payload: CreateWalletRequest): Promise<WalletResponse> {
    const { data } = await apiClient.post<WalletResponse>('/wallets', payload);
    return data;
  },

  async getMyWallets(): Promise<WalletResponse[]> {
    const { data } = await apiClient.get<WalletResponse[]>('/wallets');
    return data;
  },

  async getWalletById(id: string): Promise<WalletResponse> {
    const { data } = await apiClient.get<WalletResponse>(`/wallets/${id}`);
    return data;
  },

  async freezeWallet(id: string): Promise<WalletResponse> {
    const { data } = await apiClient.post<WalletResponse>(`/wallets/${id}/freeze`);
    return data;
  },

  async activateWallet(id: string): Promise<WalletResponse> {
    const { data } = await apiClient.post<WalletResponse>(`/wallets/${id}/activate`);
    return data;
  },
};
