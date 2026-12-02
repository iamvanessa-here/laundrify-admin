import React, { useEffect, useMemo, useState } from 'react';
import { ScrollView, Text, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import Toast from 'react-native-toast-message';
import { errorMessage, http } from '../api/http';
import { Button, Chip, Empty, Field, colors, s } from '../components/ui';
import { markLocal } from '../realtime';
import { CREATE_STATUSES, Customer, OrderStatus, Service, rupiah } from '../types';

export default function AddOrderScreen() {
  const nav = useNavigation<any>();
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [services, setServices] = useState<Service[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);

  const [search, setSearch] = useState('');
  const [customerId, setCustomerId] = useState('');
  const [serviceId, setServiceId] = useState<number | null>(null);
  const [quantity, setQuantity] = useState('');
  const [status, setStatus] = useState<OrderStatus>('Menunggu');

  useEffect(() => {
    (async () => {
      try {
        const [c, sv] = await Promise.all([http.get('/customers'), http.get('/services')]);
        setCustomers(c.data.data);
        const active = (sv.data.data as Service[])
          .filter((x) => x.status === 'Aktif')
          .map((x) => ({ ...x, price: Number(x.price) }));
        setServices(active);
        setServiceId(active[0]?.id ?? null);
      } catch (e) {
        Toast.show({ type: 'error', text1: 'Gagal memuat data', text2: errorMessage(e) });
      } finally {
        setLoading(false);
      }
    })();
  }, []);

  const customer = customers.find((c) => c.id === customerId);
  const service = services.find((x) => x.id === serviceId);
  const matches = useMemo(() => {
    const t = search.trim().toLowerCase();
    if (!t || customer) return [];
    return customers.filter((c) => c.name.toLowerCase().includes(t) || c.whatsapp.includes(t)).slice(0, 5);
  }, [search, customers, customer]);

  const qty = Number.parseFloat(quantity.replace(',', '.'));
  const validQty = Number.isFinite(qty) && qty > 0;
  const total = validQty && service ? qty * service.price : 0; // total otomatis
  const belowMin = validQty && service ? qty < service.minOrder : false;

  const submit = async () => {
    if (!customer) return Toast.show({ type: 'error', text1: 'Pilih pelanggan terdaftar' });
    if (!service) return Toast.show({ type: 'error', text1: 'Pilih layanan' });
    if (!validQty) return Toast.show({ type: 'error', text1: 'Jumlah wajib diisi' });
    if (belowMin) return Toast.show({ type: 'error', text1: `Minimal ${service.minOrder} ${service.unit}` });

    setSaving(true);
    try {
      const res = await http.post('/orders', {
        customerId: customer.id,
        customer: customer.name,
        service: service.name,
        date: new Date().toISOString().slice(0, 10),
        status,
        amount: total,
        weight: qty,
      });
      markLocal(`order:created:${res.data.data.id}`);
      Toast.show({ type: 'success', text1: res.data.message });
      nav.goBack();
    } catch (e) {
      Toast.show({ type: 'error', text1: 'Gagal menyimpan pesanan', text2: errorMessage(e) });
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <View style={s.screen}><Empty loading text="" /></View>;

  return (
    <ScrollView style={s.screen} contentContainerStyle={{ padding: 16 }} keyboardShouldPersistTaps="handled">
      <Field
        label="Pelanggan (cari nama / WhatsApp)"
        value={customer ? customer.name : search}
        onChangeText={(t) => {
          setCustomerId('');
          setSearch(t);
        }}
        placeholder="Ketik untuk mencari..."
      />
      {matches.map((c) => (
        <Text
          key={c.id}
          onPress={() => {
            setCustomerId(c.id);
            setSearch(c.name);
          }}
          style={{ padding: 10, backgroundColor: '#fff', borderWidth: 1, borderColor: colors.border, marginTop: -6 }}
        >
          {c.name} · {c.whatsapp}
        </Text>
      ))}

      <Text style={[s.label, { marginTop: 8 }]}>Layanan</Text>
      <View style={{ flexDirection: 'row', flexWrap: 'wrap', marginBottom: 12 }}>
        {services.map((x) => (
          <Chip key={x.id} label={`${x.name} (${rupiah(x.price)}/${x.unit})`} active={x.id === serviceId} onPress={() => setServiceId(x.id)} />
        ))}
      </View>

      <Field
        label={`Jumlah (${service?.unit ?? 'kg'})${service ? ` — minimal ${service.minOrder}` : ''}`}
        value={quantity}
        onChangeText={setQuantity}
        keyboardType="decimal-pad"
        error={belowMin && service ? `Minimal ${service.minOrder} ${service.unit}` : undefined}
      />

      <Text style={s.label}>Status</Text>
      <View style={{ flexDirection: 'row', flexWrap: 'wrap', marginBottom: 12 }}>
        {CREATE_STATUSES.map((st) => (
          <Chip key={st} label={st} active={status === st} onPress={() => setStatus(st)} />
        ))}
      </View>

      <View style={{ backgroundColor: '#fff', borderRadius: 12, padding: 16, marginBottom: 12, borderWidth: 1, borderColor: colors.border }}>
        <Text style={s.muted}>Total</Text>
        <Text style={{ fontSize: 24, fontWeight: '700', color: colors.primary }}>{rupiah(total)}</Text>
      </View>

      <Button icon="check" title={saving ? 'Menyimpan...' : 'Simpan Pesanan'} onPress={submit} loading={saving} />
    </ScrollView>
  );
}
