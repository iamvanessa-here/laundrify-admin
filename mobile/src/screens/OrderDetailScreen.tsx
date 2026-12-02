import React, { useCallback, useEffect, useState } from 'react';
import { Alert, ScrollView, Text, View } from 'react-native';
import { useNavigation, useRoute } from '@react-navigation/native';
import Toast from 'react-native-toast-message';
import { errorMessage, http } from '../api/http';
import { Badge, Button, Chip, Empty, s } from '../components/ui';
import { markLocal, useRealtime } from '../realtime';
import { ORDER_STATUSES, Order, OrderStatus, rupiah } from '../types';

export default function OrderDetailScreen() {
  const nav = useNavigation<any>();
  const { id } = useRoute<any>().params as { id: string };
  const [order, setOrder] = useState<Order | null>(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    try {
      const res = await http.get('/orders');
      const found = (res.data.data as Order[]).find((o) => o.id === id) ?? null;
      setOrder(found);
    } catch (e) {
      Toast.show({ type: 'error', text1: 'Gagal memuat pesanan', text2: errorMessage(e) });
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    load();
  }, [load]);

  useRealtime(['order:updated', 'order:deleted'], load);

  const setStatus = async (status: OrderStatus) => {
    if (!order || status === order.status) return;
    setBusy(true);
    try {
      const res = await http.put(`/orders/${order.id}`, { status });
      markLocal(`order:updated:${order.id}`);
      setOrder(res.data.data);
      Toast.show({ type: 'success', text1: res.data.message });
    } catch (e) {
      Toast.show({ type: 'error', text1: 'Gagal memperbarui status', text2: errorMessage(e) });
    } finally {
      setBusy(false);
    }
  };

  const remove = () =>
    Alert.alert('Hapus pesanan', `Hapus ${id}?`, [
      { text: 'Batal', style: 'cancel' },
      {
        text: 'Hapus',
        style: 'destructive',
        onPress: async () => {
          setBusy(true);
          try {
            const res = await http.delete(`/orders/${id}`);
            markLocal(`order:deleted:${id}`);
            Toast.show({ type: 'success', text1: res.data.message });
            nav.goBack();
          } catch (e) {
            Toast.show({ type: 'error', text1: 'Gagal menghapus', text2: errorMessage(e) });
            setBusy(false);
          }
        },
      },
    ]);

  if (!order) return <View style={s.screen}><Empty loading={loading} text="Pesanan tidak ditemukan" /></View>;

  const rows: [string, string][] = [
    ['ID', order.id],
    ['Pelanggan', order.customer],
    ['Layanan', order.service],
    ['Jumlah', String(order.weight)],
    ['Tanggal', order.date],
    ['Total', rupiah(order.amount)],
  ];

  return (
    <ScrollView style={s.screen} contentContainerStyle={{ padding: 16 }}>
      <View style={{ flexDirection: 'row', marginBottom: 12 }}>
        <Badge status={order.status} />
      </View>
      {rows.map(([k, v]) => (
        <View key={k} style={{ flexDirection: 'row', justifyContent: 'space-between', paddingVertical: 8 }}>
          <Text style={s.muted}>{k}</Text>
          <Text style={s.title}>{v}</Text>
        </View>
      ))}

      <Text style={[s.muted, { marginTop: 20, marginBottom: 8 }]}>Ubah status</Text>
      <View style={{ flexDirection: 'row', flexWrap: 'wrap' }}>
        {ORDER_STATUSES.map((st) => (
          <Chip key={st} label={st} active={order.status === st} onPress={() => !busy && setStatus(st)} />
        ))}
      </View>

      <View style={{ marginTop: 24 }}>
        <Button icon="trash-2" title="Hapus Pesanan" variant="danger" onPress={remove} disabled={busy} />
      </View>
    </ScrollView>
  );
}
