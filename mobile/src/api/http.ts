import axios from 'axios';
import * as SecureStore from 'expo-secure-store';
import { API_BASE } from '../config';

const TOKEN_KEY = 'laundrify_token';

let token: string | null = null;
let onUnauthorized: (() => void) | null = null;

export const loadToken = async () => {
  token = await SecureStore.getItemAsync(TOKEN_KEY);
  return token;
};
export const getToken = () => token;
export const saveToken = async (t: string) => {
  token = t;
  await SecureStore.setItemAsync(TOKEN_KEY, t);
};
export const clearToken = async () => {
  token = null;
  await SecureStore.deleteItemAsync(TOKEN_KEY);
};
export const setUnauthorizedHandler = (fn: (() => void) | null) => {
  onUnauthorized = fn;
};

export const http = axios.create({ baseURL: API_BASE, timeout: 10000 });

http.interceptors.request.use((config) => {
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

http.interceptors.response.use(
  (r) => r,
  (error) => {
    const isLogin = String(error.config?.url || '').includes('/auth/login');
    if (error.response?.status === 401 && !isLogin) onUnauthorized?.();
    return Promise.reject(error);
  }
);

/* Ambil pesan error dari envelope API: { message, error } */
export const errorMessage = (e: any): string => {
  const d = e?.response?.data;
  if (d) return d.error ? `${d.message}: ${d.error}` : d.message || 'Terjadi kesalahan';
  if (e?.code === 'ECONNABORTED' || e?.message === 'Network Error') {
    return 'Tidak dapat terhubung ke server';
  }
  return e?.message || 'Terjadi kesalahan';
};
