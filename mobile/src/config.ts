import { Platform } from 'react-native';

/* Isi EXPO_PUBLIC_API_URL di mobile/.env dengan IP LAN laptop, mis. http://192.168.1.10:3001.
   Default: emulator Android memakai 10.0.2.2, lainnya localhost. */
const fallback =
  Platform.OS === 'android' ? 'http://10.0.2.2:3001' : 'http://localhost:3001';

export const ORIGIN = (process.env.EXPO_PUBLIC_API_URL || fallback).replace(/\/+$/, '');
export const API_BASE = `${ORIGIN}/api/v1`;
