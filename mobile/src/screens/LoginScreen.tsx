import React, { useState } from 'react';
import { KeyboardAvoidingView, Platform, Text, View } from 'react-native';
import Toast from 'react-native-toast-message';
import { useAuth } from '../auth/AuthContext';
import { Button, Field, colors, s } from '../components/ui';

export default function LoginScreen() {
  const { signIn } = useAuth();
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [loading, setLoading] = useState(false);

  const submit = async () => {
    if (!username.trim() || !password) {
      Toast.show({ type: 'error', text1: 'Username dan password wajib diisi' });
      return;
    }
    setLoading(true);
    try {
      await signIn(username.trim(), password);
      Toast.show({ type: 'success', text1: 'Login berhasil' });
    } catch (e: any) {
      Toast.show({ type: 'error', text1: 'Login gagal', text2: e.message });
    } finally {
      setLoading(false);
    }
  };

  return (
    <KeyboardAvoidingView
      style={[s.screen, { justifyContent: 'center', padding: 24 }]}
      behavior={Platform.OS === 'ios' ? 'padding' : undefined}
    >
      <View>
        <Text style={{ fontSize: 28, fontWeight: '700', color: colors.primary, marginBottom: 4 }}>Laundrify</Text>
        <Text style={[s.muted, { marginBottom: 24 }]}>Masuk sebagai admin</Text>
        <Field label="Username" value={username} onChangeText={setUsername} autoCapitalize="none" />
        <Field label="Password" value={password} onChangeText={setPassword} secureTextEntry />
        <Button title="Masuk" onPress={submit} loading={loading} />
      </View>
    </KeyboardAvoidingView>
  );
}
