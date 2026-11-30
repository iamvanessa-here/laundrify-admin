import { io, Socket } from 'socket.io-client';
import { SOCKET_URL, getToken } from './client';

let socket: Socket | null = null;

/* Satu koneksi bersama; dibuat saat pertama dipakai (setelah login). */
export const getSocket = (): Socket => {
  if (!socket) {
    socket = io(SOCKET_URL, {
      auth: (cb) => cb({ token: getToken() }),
    });
  }
  return socket;
};

export const disconnectSocket = () => {
  socket?.disconnect();
  socket = null;
};

/* Perubahan yang dibuat klien ini sendiri, supaya tidak dianggap "dari klien lain". */
const localChanges = new Map<string, number>();
const LOCAL_TTL_MS = 5000;

export const markLocalChange = (key: string | number) => {
  localChanges.set(String(key), Date.now());
};

export const isLocalChange = (key: string | number | undefined): boolean => {
  if (key === undefined) return false;
  const at = localChanges.get(String(key));
  return at !== undefined && Date.now() - at < LOCAL_TTL_MS;
};
