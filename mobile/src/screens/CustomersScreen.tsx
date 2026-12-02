import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { FlatList, Text, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import Toast from 'react-native-toast-message';
import { errorMessage, http } from '../api/http';
import { Card, Empty, Fab, Icon, IconName, SearchBar, colors, s } from '../components/ui';
import { useRealtime } from '../realtime';
import { Customer, Order } from '../types';

const normalizeName = (name = '') => name.trim().toLowerCase();

/* Sama dengan getCustomerOrders di web: cocokkan lewat customerId, nama hanya untuk data lama. */
const getCustomerOrders = (orders: Order[], customer: Customer, customers: Customer[]) =>
  orders.filter((order) => {
    if (order.customerId) return order.customerId === customer.id;

    const legacyNameMatches = customers.filter(
      (item) => normalizeName(item.name) === normalizeName(order.customer || '')
    );
    return legacyNameMatches.length === 1 && legacyNameMatches[0].id === customer.id;
  });

const StatCard = ({ title, value, subtitle, icon, color, bg }: {
  title: string;
  value: number;
  subtitle?: string;
  icon: IconName;
  color: string;
  bg: string;
}) => (
  <View
    style={{
      width: '48%',
      backgroundColor: '#fff',
      borderRadius: 12,
      padding: 14,
      marginBottom: 12,
      borderWidth: 1,
      borderColor: colors.border,
    }}
  >
    <View style={{ width: 36, height: 36, borderRadius: 10, backgroundColor: bg, alignItems: 'center', justifyContent: 'center' }}>
      <Icon name={icon} size={18} color={color} />
    </View>
    <Text style={[s.muted, { marginTop: 10 }]}>{title}</Text>
    <Text style={{ fontSize: 22, fontWeight: '700', color: colors.text }}>{value}</Text>
    {!!subtitle && <Text style={{ fontSize: 12, color: colors.muted }}>{subtitle}</Text>}
  </View>
);

export default function CustomersScreen() {
  const nav = useNavigation<any>();
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [orders, setOrders] = useState<Order[]>([]);
  const [loading, setLoading] = useState(true);
  const [q, setQ] = useState('');
  // Bulan berjalan, sama dengan nilai awal selectedMonth di web
  const month = new Date().toISOString().slice(0, 7);

  const load = useCallback(async () => {
    try {
      const [c, o] = await Promise.all([http.get('/customers'), http.get('/orders')]);
      setCustomers(c.data.data);
      setOrders(o.data.data);
    } catch (e) {
      Toast.show({ type: 'error', text1: 'Gagal memuat pelanggan', text2: errorMessage(e) });
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => nav.addListener('focus', load), [nav, load]);
  useRealtime(['customer:created', 'customer:updated', 'order:created', 'order:updated', 'order:deleted'], load);

  // Perhitungan sama dengan stats di web (Pelanggan.tsx)
  const stats = useMemo(() => {
    const total = customers.length;
    const newCustomers = customers.filter((c) => c.regDate?.startsWith(month)).length;
    const returning = customers.filter((c) => getCustomerOrders(orders, c, customers).length >= 2).length;
    const returningPercent = total > 0 ? ((returning / total) * 100).toFixed(1) : '0';
    const activeOrders = orders.filter((o) => o.status === 'Dalam Proses').length;
    return { total, newCustomers, returning, returningPercent, activeOrders };
  }, [customers, orders, month]);

  const term = q.trim().toLowerCase();
  const shown = customers.filter(
    (c) => !term || c.name.toLowerCase().includes(term) || c.email.toLowerCase().includes(term) || c.whatsapp.includes(term)
  );

  const header = (
    <View style={{ padding: 16, paddingBottom: 8 }}>
      <View style={{ flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between' }}>
        <StatCard title="Total Pelanggan" value={stats.total} icon="users" color="#2563EB" bg="#DBEAFE" />
        <StatCard title="Pelanggan Baru" value={stats.newCustomers} subtitle={`Bulan ${month}`} icon="user-plus" color="#10B981" bg="#D1FAE5" />
        <StatCard title="Pelanggan Kembali" value={stats.returning} subtitle={`${stats.returningPercent}% dari total`} icon="refresh-cw" color="#8B5CF6" bg="#EDE9FE" />
        <StatCard title="Pesanan Aktif" value={stats.activeOrders} icon="clock" color="#F59E0B" bg="#FEF3C7" />
      </View>
      <SearchBar value={q} onChangeText={setQ} placeholder="Cari nama, email, WhatsApp..." />
    </View>
  );

  return (
    <View style={s.screen}>
      <FlatList
        data={shown}
        keyExtractor={(c) => c.id}
        ListHeaderComponent={header}
        keyboardShouldPersistTaps="handled"
        contentContainerStyle={{ paddingBottom: 96 }}
        ListEmptyComponent={<Empty loading={loading} text="Belum ada pelanggan" />}
        renderItem={({ item }) => (
          <Card onPress={() => nav.navigate('CustomerForm', { customer: item })}>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' }}>
              <Text style={s.title}>{item.name}</Text>
              <Icon name="edit-2" size={16} color={colors.primary} />
            </View>
            <Text style={s.muted}>{item.whatsapp} · {item.email}</Text>
            {!!item.address && <Text style={s.muted}>{item.address}</Text>}
          </Card>
        )}
      />
      <Fab onPress={() => nav.navigate('CustomerForm', {})} />
    </View>
  );
}
