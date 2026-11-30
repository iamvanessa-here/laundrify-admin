import { useEffect, useRef } from 'react';
import { getSocket, isLocalChange } from '../api/socket';

type Handler = (event: string, payload: any, isLocal: boolean) => void;

/* Berlangganan event Socket.IO; handler selalu memakai versi terbaru. */
export const useRealtime = (events: string[], handler: Handler) => {
  const handlerRef = useRef(handler);
  handlerRef.current = handler;
  const key = events.join('|');

  useEffect(() => {
    const socket = getSocket();
    const listeners = events.map((event) => {
      /* tunggu sebentar: event socket bisa tiba sebelum respons HTTP yang menandai perubahan lokal */
      const fn = (payload: any) =>
        window.setTimeout(
          () => handlerRef.current(event, payload, isLocalChange(`${event}:${payload?.id}`)),
          300
        );
      socket.on(event, fn);
      return [event, fn] as const;
    });
    return () => listeners.forEach(([event, fn]) => socket.off(event, fn));
  }, [key]);
};
