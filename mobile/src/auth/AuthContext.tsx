import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import * as SecureStore from 'expo-secure-store';
import { clearToken, errorMessage, http, loadToken, saveToken, setUnauthorizedHandler } from '../api/http';
import { connectSocket, disconnectSocket } from '../realtime';

interface AuthState {
  ready: boolean;
  signedIn: boolean;
  username: string | null;
  signIn: (username: string, password: string) => Promise<void>;
  signOut: () => Promise<void>;
}
const Ctx = createContext<AuthState | null>(null);
const USERNAME_KEY = 'laundrify_username';

export const AuthProvider = ({ children }: { children: React.ReactNode }) => {
  const [ready, setReady] = useState(false);
  const [signedIn, setSignedIn] = useState(false);
  const [username, setUsername] = useState<string | null>(null);

  const signOut = useCallback(async () => {
    try {
      await http.post('/auth/logout');
    } catch {
      // server tidak terjangkau: tetap keluar di sisi perangkat
    }
    disconnectSocket();
    await clearToken();
    await SecureStore.deleteItemAsync(USERNAME_KEY);
    setUsername(null);
    setSignedIn(false);
  }, []);

  useEffect(() => {
    setUnauthorizedHandler(() => {
      disconnectSocket();
      clearToken().then(() => setSignedIn(false));
    });
    loadToken().then(async (t) => {
      if (t) {
        connectSocket();
        setUsername(await SecureStore.getItemAsync(USERNAME_KEY));
      }
      setSignedIn(!!t);
      setReady(true);
    });
    return () => setUnauthorizedHandler(null);
  }, []);

  const signIn = async (username: string, password: string) => {
    try {
      const res = await http.post('/auth/login', { username, password });
      await saveToken(res.data.data.token);
      await SecureStore.setItemAsync(USERNAME_KEY, username);
      setUsername(username);
      connectSocket();
      setSignedIn(true);
    } catch (e) {
      throw new Error(errorMessage(e));
    }
  };

  return <Ctx.Provider value={{ ready, signedIn, username, signIn, signOut }}>{children}</Ctx.Provider>;
};

export const useAuth = () => {
  const c = useContext(Ctx);
  if (!c) throw new Error('useAuth di luar AuthProvider');
  return c;
};
