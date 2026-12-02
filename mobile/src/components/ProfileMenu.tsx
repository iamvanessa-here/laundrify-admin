import React, { useState } from 'react';
import { Modal, Pressable, Text, View, useWindowDimensions } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useAuth } from '../auth/AuthContext';
import { Button, colors } from './ui';

/* Avatar admin seperti header web: lingkaran biru dengan inisial putih + nama "Admin".
   Dipasang sekali sebagai headerRight di navigator, jadi sama di semua layar utama. */
const initialsOf = (username: string | null) => (username ? username.trim().slice(0, 2).toUpperCase() : 'AD');
const nameOf = (username: string | null) =>
  username ? username.trim().charAt(0).toUpperCase() + username.trim().slice(1) : 'Admin';

const Avatar = ({ initials, size }: { initials: string; size: number }) => (
  <View
    style={{
      width: size, height: size, borderRadius: size / 2, backgroundColor: colors.primary,
      alignItems: 'center', justifyContent: 'center',
    }}
  >
    <Text style={{ color: '#fff', fontWeight: '700', fontSize: size >= 48 ? 16 : 12 }}>{initials}</Text>
  </View>
);

export default function ProfileMenu() {
  const { username, signOut } = useAuth();
  const [open, setOpen] = useState(false);
  const { width } = useWindowDimensions();
  const insets = useSafeAreaInsets();
  const initials = initialsOf(username);
  const name = nameOf(username);
  const showName = width >= 360; // layar sempit: cukup avatar (seperti web)

  return (
    <>
      {/* area sentuh minimal 44x44 */}
      <Pressable
        onPress={() => setOpen(true)}
        accessibilityLabel="Menu profil"
        style={{ minWidth: 44, minHeight: 44, flexDirection: 'row', alignItems: 'center', justifyContent: 'center', marginRight: 8 }}
      >
        <Avatar initials={initials} size={34} />
        {showName && (
          <Text style={{ marginLeft: 8, fontSize: 13, fontWeight: '600', color: colors.text }}>{name}</Text>
        )}
      </Pressable>

      <Modal visible={open} transparent animationType="slide" onRequestClose={() => setOpen(false)}>
        <Pressable style={{ flex: 1, backgroundColor: 'rgba(0,0,0,0.35)', justifyContent: 'flex-end' }} onPress={() => setOpen(false)}>
          {/* onStartShouldSetResponder: sentuhan di dalam sheet tidak menutup modal */}
          <View
            onStartShouldSetResponder={() => true}
            style={{
              backgroundColor: '#fff', borderTopLeftRadius: 16, borderTopRightRadius: 16,
              padding: 20, paddingBottom: 20 + insets.bottom,
            }}
          >
            <View style={{ flexDirection: 'row', alignItems: 'center', marginBottom: 16 }}>
              <Avatar initials={initials} size={48} />
              <View style={{ marginLeft: 12 }}>
                <Text style={{ fontSize: 16, fontWeight: '700', color: colors.text }}>{name}</Text>
                <Text style={{ fontSize: 13, color: colors.muted }}>Administrator</Text>
              </View>
            </View>
            <Button
              icon="log-out"
              title="Keluar"
              variant="danger"
              onPress={() => {
                setOpen(false);
                signOut(); // POST /auth/logout, hapus token, kembali ke login
              }}
            />
            <Button title="Batal" variant="ghost" onPress={() => setOpen(false)} />
          </View>
        </Pressable>
      </Modal>
    </>
  );
}
