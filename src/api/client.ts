/* Alamat server dari .env (REACT_APP_API_URL), mis. http://192.168.1.10:3001 */
export const ORIGIN = (
  process.env.REACT_APP_API_URL || 'http://localhost:3001'
).replace(/\/+$/, '');
export const API_BASE = `${ORIGIN}/api/v1`;
export const SOCKET_URL = ORIGIN;

const TOKEN_KEY = 'laundrify_token';

export const getToken = (): string | null => localStorage.getItem(TOKEN_KEY);
export const setToken = (token: string) => localStorage.setItem(TOKEN_KEY, token);
export const clearToken = () => localStorage.removeItem(TOKEN_KEY);

/** Header Authorization untuk dipakai di setiap fetch ke API yang dilindungi. */
export const authHeader = (): Record<string, string> => ({
  Authorization: `Bearer ${getToken()}`,
});
