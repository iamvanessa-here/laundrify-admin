import React, { useState } from 'react';
import { ScrollView, Text, View } from 'react-native';
import { useNavigation, useRoute } from '@react-navigation/native';
import Toast from 'react-native-toast-message';
import { errorMessage, http } from '../api/http';
import { Button, Chip, Field, s } from '../components/ui';
import { markLocal } from '../realtime';
import { Service } from '../types';

const CATEGORIES = ['Laundry kiloan', 'Laundry satuan', 'Laundry express'];

export default function ServiceFormScreen() {
  const nav = useNavigation<any>();
  const existing: Service | undefined = useRoute<any>().params?.service;
  const [name, setName] = useState(existing?.name ?? '');
  const [price, setPrice] = useState(existing ? String(existing.price) : '');
  const [unit, setUnit] = useState(existing?.unit ?? 'kg');
  const [category, setCategory] = useState(existing?.category ?? CATEGORIES[0]);
  const [processingTime, setProcessingTime] = useState(existing?.processingTime ?? '2 hari');
  const [minOrder, setMinOrder] = useState(existing ? String(existing.minOrder) : '1');
  const [status, setStatus] = useState<'Aktif' | 'Nonaktif'>(existing?.status ?? 'Aktif');
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [saving, setSaving] = useState(false);

  const submit = async () => {
    const e: Record<string, string> = {};
    if (!name.trim()) e.name = 'Nama wajib diisi';
    if (!(Number(price) > 0)) e.price = 'Harga harus angka positif';
    if (!unit.trim()) e.unit = 'Satuan wajib diisi';
    if (!processingTime.trim()) e.processingTime = 'Waktu pengerjaan wajib diisi';
    if (!(Number(minOrder) >= 0)) e.minOrder = 'Minimum harus angka >= 0';
    setErrors(e);
    if (Object.keys(e).length) return;

    setSaving(true);
    try {
      const body = {
        name: name.trim(),
        price: Number(price),
        unit: unit.trim(),
        category,
        processingTime: processingTime.trim(),
        minOrder: Number(minOrder),
        status,
        isPopular: existing?.isPopular ?? false,
      };
      const res = existing
        ? await http.put(`/services/${existing.id}`, body)
        : await http.post('/services', body);
      markLocal(`${existing ? 'service:updated' : 'service:created'}:${res.data.data.id}`);
      Toast.show({ type: 'success', text1: res.data.message });
      nav.goBack();
    } catch (err) {
      Toast.show({ type: 'error', text1: 'Gagal menyimpan layanan', text2: errorMessage(err) });
    } finally {
      setSaving(false);
    }
  };

  return (
    <ScrollView style={s.screen} contentContainerStyle={{ padding: 16 }} keyboardShouldPersistTaps="handled">
      <Field label="Nama layanan" value={name} onChangeText={setName} error={errors.name} />
      <Field label="Harga" value={price} onChangeText={setPrice} keyboardType="numeric" error={errors.price} />
      <Field label="Satuan (kg, lembar, ...)" value={unit} onChangeText={setUnit} autoCapitalize="none" error={errors.unit} />
      <Text style={s.label}>Kategori</Text>
      <View style={{ flexDirection: 'row', flexWrap: 'wrap', marginBottom: 12 }}>
        {CATEGORIES.map((c) => (
          <Chip key={c} label={c} active={category === c} onPress={() => setCategory(c)} />
        ))}
      </View>
      <Field label="Waktu pengerjaan" value={processingTime} onChangeText={setProcessingTime} error={errors.processingTime} />
      <Field label="Minimum pesanan" value={minOrder} onChangeText={setMinOrder} keyboardType="numeric" error={errors.minOrder} />
      <Text style={s.label}>Status</Text>
      <View style={{ flexDirection: 'row', marginBottom: 16 }}>
        {(['Aktif', 'Nonaktif'] as const).map((st) => (
          <Chip key={st} label={st} active={status === st} onPress={() => setStatus(st)} />
        ))}
      </View>
      <Button icon="check" title={saving ? 'Menyimpan...' : 'Simpan'} onPress={submit} loading={saving} />
    </ScrollView>
  );
}
