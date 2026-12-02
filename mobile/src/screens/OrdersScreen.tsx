import React, { useCallback, useEffect, useState } from 'react';
import { FlatList, ScrollView, Text, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import Toast from 'react-native-toast-message';
import { errorMessage, http } from '../api/http';
import { Badge, Card, Chip, Empty, Fab, SearchBar, colors, s } from '../components/ui';
import { useRealtime } from '../realtime';
import { ORDER_STATUSES, Order, rupiah } from '../types';

export default function OrdersScreen() {
  const nav = useNavigation<any>();
  const [orders, setOrders] = useState<Order[]>([]);
  const [loading, setLoading] = useState(true);
  const [q, setQ] = useState('');
  const [status, setStatus] = useState<string>('Semua');

  const load = useCallback(async () => {
    try {
      const params: Record<string, string> = {};
      if (q.trim()) params.q = q.trim();
      if (status !== 'Semua') params.status = status;
      const res = await http.get('/orders', { params });
      setOrders(res.data.data);
    } catch (e) {
      Toast.show({ type: 'error', text1: 'Gagal memuat pesanan', text2: errorMessage(e) });
    } finally {
      setLoading(false);
    }
  }, [q, status]);

  // debounce pencarian; refetch saat filter berubah
  useEffect(() => {
    const t = setTimeout(load, 300);
    return () => clearTimeout(t);
  }, [load]);

  // segarkan saat kembali dari layar detail/tambah
  useEffect(() => nav.addListener('focus', load), [nav, load]);

  useRealtime(['order:created', 'order:updated', 'order:deleted'], load);

  return (
    <View style={s.screen}>
      <View style={{ padding: 16, paddingBottom: 8 }}>
        <SearchBar value={q} onChangeText={setQ} placeholder="Cari ID, pelanggan, layanan..." />
        <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ marginTop: 10 }}>
          {['Semua', ...ORDER_STATUSES].map((st) => (
            <Chip key={st} label={st} active={status === st} onPress={() => setStatus(st)} />
          ))}
        </ScrollView>
      </View>

      <FlatList
        data={orders}
        keyExtractor={(o) => o.id}
        ListEmptyComponent={<Empty loading={loading} text="Tidak ada pesanan" />}
        renderItem={({ item }) => (
          <Card onPress={() => nav.navigate('OrderDetail', { id: item.id })}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
              <Text style={s.title}>{item.customer}</Text>
              <Badge status={item.status} />
            </View>
            <Text style={s.muted}>{item.id} · {item.service}</Text>
            <Text style={{ marginTop: 4, fontWeight: '600', color: colors.text }}>{rupiah(item.amount)}</Text>
          </Card>
        )}
      />

      <Fab onPress={() => nav.navigate('AddOrder')} />
    </View>
  );
}
