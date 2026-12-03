import React from 'react';
import { ActivityIndicator, Pressable, StyleSheet, Text, TextInput, TextInputProps, View } from 'react-native';
import { Feather } from '@expo/vector-icons';
import { OrderStatus } from '../types';

export const colors = {
  primary: '#2563EB',
  bg: '#F5F9FF',
  text: '#1F2937',
  muted: '#64748B',
  border: '#E5E7EB',
  danger: '#EF4444',
};

export const statusColor: Record<OrderStatus, string> = {
  Menunggu: '#F59E0B',
  'Dalam Proses': '#3B82F6',
  Selesai: '#10B981',
  Dibatalkan: '#EF4444',
};

export type IconName = React.ComponentProps<typeof Feather>['name'];

/* Ikon outline (Feather) setara ikon web; ukuran & warna konsisten (aktif = primary, tidak aktif = muted). */
export const Icon = ({ name, size = 20, color = colors.muted }: { name: IconName; size?: number; color?: string }) => (
  <Feather name={name} size={size} color={color} />
);

export const Button = ({ title, onPress, loading, disabled, variant = 'primary', icon }: {
  icon?: IconName;
  title: string;
  onPress: () => void;
  loading?: boolean;
  disabled?: boolean;
  variant?: 'primary' | 'danger' | 'ghost';
}) => (
  <Pressable
    onPress={onPress}
    disabled={loading || disabled}
    style={[
      s.btn,
      variant === 'danger' && { backgroundColor: colors.danger },
      variant === 'ghost' && { backgroundColor: 'transparent', borderWidth: 1, borderColor: colors.border },
      (loading || disabled) && { opacity: 0.6 },
    ]}
  >
    {loading ? (
      <ActivityIndicator color={variant === 'ghost' ? colors.primary : '#fff'} />
    ) : (
      <View style={{ flexDirection: 'row', alignItems: 'center' }}>
        {icon && <Icon name={icon} size={18} color={variant === 'ghost' ? colors.text : '#fff'} />}
        <Text style={[s.btnText, variant === 'ghost' && { color: colors.text }, icon ? { marginLeft: 8 } : null]}>{title}</Text>
      </View>
    )}
  </Pressable>
);

export const Field = ({ label, error, ...props }: TextInputProps & { label: string; error?: string }) => (
  <View style={{ marginBottom: 12 }}>
    <Text style={s.label}>{label}</Text>
    <TextInput
      {...props}
      style={[s.input, error ? { borderColor: colors.danger } : null]}
      placeholderTextColor="#94A3B8"
    />
    {!!error && <Text style={s.error}>{error}</Text>}
  </View>
);

export const Fab = ({ onPress }: { onPress: () => void }) => (
  <Pressable
    onPress={onPress}
    style={{
      position: 'absolute', right: 20, bottom: 24, backgroundColor: colors.primary,
      width: 56, height: 56, borderRadius: 28, alignItems: 'center', justifyContent: 'center', elevation: 4,
    }}
  >
    <Icon name="plus" size={26} color="#fff" />
  </Pressable>
);

export const SearchBar = (props: TextInputProps) => (
  <View style={[s.input, { flexDirection: 'row', alignItems: 'center', paddingVertical: 0 }]}>
    <Icon name="search" size={18} />
    <TextInput {...props} placeholderTextColor="#94A3B8" style={{ flex: 1, padding: 12, fontSize: 15, color: colors.text }} />
  </View>
);

export const Chip = ({ label, active, onPress }: { label: string; active: boolean; onPress: () => void }) => (
  <Pressable
    onPress={onPress}
    style={[s.chip, active && { backgroundColor: colors.primary, borderColor: colors.primary }]}
  >
    <Text style={{ color: active ? '#fff' : colors.text, fontSize: 13 }}>{label}</Text>
  </Pressable>
);

export const Badge = ({ status }: { status: OrderStatus }) => (
  <View
    style={{
      backgroundColor: statusColor[status] ?? '#999',
      paddingHorizontal: 8,
      paddingVertical: 2,
      borderRadius: 10,
    }}
  >
    <Text style={{ color: '#fff', fontSize: 12, fontWeight: '600' }}>{status}</Text>
  </View>
);

export const Card = ({ children, onPress }: { children: React.ReactNode; onPress?: () => void }) => (
  <Pressable onPress={onPress} style={s.card}>
    {children}
  </Pressable>
);

export const Empty = ({ loading, text }: { loading: boolean; text: string }) =>
  loading ? (
    <ActivityIndicator style={{ marginTop: 32 }} color={colors.primary} />
  ) : (
    <Text style={{ textAlign: 'center', color: colors.muted, marginTop: 32 }}>{text}</Text>
  );

export const s = StyleSheet.create({
  btn: { backgroundColor: colors.primary, padding: 14, borderRadius: 10, alignItems: 'center', marginVertical: 4 },
  btnText: { color: '#fff', fontWeight: '600', fontSize: 15 },
  label: { fontSize: 13, color: colors.muted, marginBottom: 4 },
  input: {
    backgroundColor: '#fff',
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: 10,
    padding: 12,
    fontSize: 15,
    color: colors.text,
  },
  error: { color: colors.danger, fontSize: 12, marginTop: 2 },
  chip: {
    paddingHorizontal: 12,
    paddingVertical: 6,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.border,
    backgroundColor: '#fff',
    marginRight: 8,
  },
  card: {
    backgroundColor: '#fff',
    borderRadius: 12,
    padding: 14,
    marginHorizontal: 16,
    marginBottom: 10,
    borderWidth: 1,
    borderColor: colors.border,
  },
  screen: { flex: 1, backgroundColor: colors.bg },
  title: { fontSize: 16, fontWeight: '600', color: colors.text },
  muted: { color: colors.muted, fontSize: 13 },
});
