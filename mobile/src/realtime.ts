import { useEffect, useRef } from 'react';
import { io, Socket } from 'socket.io-client';
import Toast from 'react-native-toast-message';
import { ORIGIN } from './config';
import { getToken } from './api/http';

let socket: Socket | null = null;

export const connectSocket = () => {
  if (socket) return socket;
  socket = io(ORIGIN, { auth: (cb) => cb({ token: getToken() }) });
  return socket;
};

export const disconnectSocket = () => {
  socket?.disconnect();
  socket = null;
};

/* Perubahan buatan perangkat ini sendiri tidak perlu toast "klien lain". */
const local = new Map<string, number>();
export const markLocal = (key: string | number) => local.set(String(key), Date.now());
const isLocal = (key: string) => Date.now() - (local.get(key) ?? 0) < 5000;

/* Dipakai layar: hanya menyegarkan data saat ada perubahan dari klien lain. */
export const useRealtime = (events: string[], onChange: () => void) => {
  const ref = useRef(onChange);
  ref.current = onChange;
  const key = events.join('|');

  useEffect(() => {
    const s = connectSocket();
    const fns = events.map((ev) => {
      const fn = (payload: any) => {
        // tunggu sebentar: event bisa tiba sebelum respons HTTP yang menandai perubahan lokal
        setTimeout(() => {
          if (!isLocal(`${ev}:${payload?.id}`)) ref.current();
        }, 300);
      };
      s.on(ev, fn);
      return [ev, fn] as const;
    });
    return () => fns.forEach(([ev, fn]) => s.off(ev, fn));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key]);
};

const ALL_EVENTS = [
  'order:created', 'order:updated', 'order:deleted',
  'customer:created', 'customer:updated',
  'service:created', 'service:updated', 'service:deleted',
];

/* Dipasang SEKALI di root: toast untuk setiap perubahan di layar mana pun.
   Aksi milik sendiri dilewati karena layar sudah menampilkan toast sukses (agar tidak dobel). */
export const useGlobalNotifications = (enabled: boolean) => {
  useEffect(() => {
    if (!enabled) return;
    const s = connectSocket();
    const fns = ALL_EVENTS.map((ev) => {
      const fn = (payload: any) => {
        setTimeout(() => {
          if (isLocal(`${ev}:${payload?.id}`) || !payload?.message) return;
          Toast.show({ type: 'info', text1: payload.message });
        }, 300);
      };
      s.on(ev, fn);
      return [ev, fn] as const;
    });
    return () => fns.forEach(([ev, fn]) => s.off(ev, fn));
  }, [enabled]);
};
