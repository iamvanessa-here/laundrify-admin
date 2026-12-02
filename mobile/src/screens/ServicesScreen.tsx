import React, { useCallback, useEffect, useState } from 'react';
import { Alert, FlatList, Pressable, ScrollView, Text, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import Toast from 'react-native-toast-message';
import { errorMessage, http } from '../api/http';
import { Card, Chip, Empty, Fab, Icon, colors, s } from '../components/ui';
import { markLocal, useRealtime } from '../realtime';
import { Service, rupiah } from '../types';

// Urutan & nilai sama dengan filter kategori di web (Layanan.tsx)
const CATEGORY_OPTIONS = [
  { label: 'Semua Kategori', value: 'Semua' },
  { label: 'Laundry kiloan', value: 'Laundry kiloan' },
  { label: 'Laundry satuan', value: 'Laundry satuan' },
  { label: 'Laundry express', value: 'Laundry express' },
];

// Form menyimpan "Laundry Kiloan" (kapital), jadi bandingkan tanpa beda huruf besar/kecil & spasi
const sameCategory = (a: string, b: string) => a.trim().toLowerCase() === b.trim().toLowerCase();

export default function ServicesScreen() {
  const nav = useNavigation<any>();
  const [services, setServices] = useState<Service[]>([]);
  const [loading, setLoading] = useState(true);
  // State terpisah dari data, jadi pilihan tetap setelah tambah/ubah/hapus dan refresh live
  const [category, setCategory] = useState('Semua');

  const load = useCallback(async () => {
    try {
      const res = await http.get('/services');
      setServices(res.data.data);
    } catch (e) {
      Toast.show({ type: 'error', text1: 'Gagal memuat layanan', text2: errorMessage(e) });
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => nav.addListener('focus', load), [nav, load]);
  useRealtime(['service:created', 'service:updated', 'service:deleted'], load);

  const remove = (svc: Service) =>
    Alert.alert('Hapus layanan', `Hapus ${svc.name}?`, [
      { text: 'Batal', style: 'cancel' },
      {
        text: 'Hapus',
        style: 'destructive',
        onPress: async () => {
          try {
            const res = await http.delete(`/services/${svc.id}`);
            markLocal(`service:deleted:${svc.id}`);
            setServices((cur) => cur.filter((x) => x.id !== svc.id));
            Toast.show({ type: 'success', text1: res.data.message });
          } catch (e) {
            Toast.show({ type: 'error', text1: 'Gagal menghapus layanan', text2: errorMessage(e) });
          }
        },
      },
    ]);

  const shown = category === 'Semua' ? services : services.filter((x) => sameCategory(x.category, category));

  return (
    <View style={s.screen}>
      <View style={{ paddingTop: 12, paddingBottom: 4 }}>
        <Text style={[s.muted, { marginHorizontal: 16, marginBottom: 6 }]}>Kategori:</Text>
        <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ paddingHorizontal: 16 }}>
          {CATEGORY_OPTIONS.map((o) => (
            <Chip key={o.value} label={o.label} active={category === o.value} onPress={() => setCategory(o.value)} />
          ))}
        </ScrollView>
      </View>
      <FlatList
        data={shown}
        keyExtractor={(x) => String(x.id)}
        contentContainerStyle={{ paddingTop: 12, paddingBottom: 96 }}
        ListEmptyComponent={
          <Empty
            loading={loading}
            text={services.length === 0 ? 'Belum ada layanan' : 'Tidak ada layanan yang cocok dengan kategori ini.'}
          />
        }
        renderItem={({ item }) => (
          <Card onPress={() => nav.navigate('ServiceForm', { service: item })}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
              <Text style={s.title}>{item.name}</Text>
              <Text style={{ color: item.status === 'Aktif' ? '#10B981' : colors.muted, fontWeight: '600' }}>{item.status}</Text>
            </View>
            <Text style={s.muted}>{item.category} · {item.processingTime} · min {item.minOrder} {item.unit}</Text>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between', marginTop: 6 }}>
              <Text style={{ fontWeight: '600' }}>{rupiah(item.price)}/{item.unit}</Text>
              <View style={{ flexDirection: 'row' }}>
                <Icon name="edit-2" size={18} color={colors.primary} />
                <Pressable onPress={() => remove(item)} hitSlop={10} style={{ marginLeft: 16 }}>
                  <Icon name="trash-2" size={18} color={colors.danger} />
                </Pressable>
              </View>
            </View>
          </Card>
        )}
      />
      <Fab onPress={() => nav.navigate('ServiceForm', {})} />
    </View>
  );
}
