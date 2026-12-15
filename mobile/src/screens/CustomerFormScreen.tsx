import React, { useState } from 'react';
import { ScrollView } from 'react-native';
import { useNavigation, useRoute } from '@react-navigation/native';
import Toast from 'react-native-toast-message';
import { errorMessage, http } from '../api/http';
import { Button, Field, s } from '../components/ui';
import { markLocal } from '../realtime';
import { Customer } from '../types';

const MAX_WHATSAPP_LENGTH = 13;

export default function CustomerFormScreen() {
  const nav = useNavigation<any>();
  const existing: Customer | undefined = useRoute<any>().params?.customer;
  const [name, setName] = useState(existing?.name ?? '');
  const [email, setEmail] = useState(existing?.email ?? '');
  const [whatsapp, setWhatsapp] = useState(existing?.whatsapp ?? '');
  const [address, setAddress] = useState(existing?.address ?? '');
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [saving, setSaving] = useState(false);

  const submit = async () => {
    const e: Record<string, string> = {};
    if (!name.trim()) e.name = 'Nama wajib diisi';
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())) e.email = 'Format email tidak valid';
    if (!whatsapp.trim()) e.whatsapp = 'WhatsApp wajib diisi';
    else if (!/^\d+$/.test(whatsapp.trim()) || whatsapp.trim().length > MAX_WHATSAPP_LENGTH) {
      e.whatsapp = `WhatsApp hanya boleh angka, maksimal ${MAX_WHATSAPP_LENGTH} digit`;
    }
    setErrors(e);
    if (Object.keys(e).length) return;

    setSaving(true);
    try {
      const body = { name: name.trim(), email: email.trim(), whatsapp: whatsapp.trim(), address: address.trim() };
      const res = existing
        ? await http.put(`/customers/${existing.id}`, body)
        : await http.post('/customers', body);
      markLocal(`${existing ? 'customer:updated' : 'customer:created'}:${res.data.data.id}`);
      Toast.show({ type: 'success', text1: res.data.message });
      nav.goBack();
    } catch (err) {
      Toast.show({ type: 'error', text1: 'Gagal menyimpan pelanggan', text2: errorMessage(err) });
    } finally {
      setSaving(false);
    }
  };

  return (
    <ScrollView style={s.screen} contentContainerStyle={{ padding: 16 }} keyboardShouldPersistTaps="handled">
      <Field label="Nama" value={name} onChangeText={setName} error={errors.name} />
      <Field label="Email" value={email} onChangeText={setEmail} autoCapitalize="none" keyboardType="email-address" error={errors.email} />
      <Field
        label="WhatsApp"
        value={whatsapp}
        onChangeText={(value) => setWhatsapp(value.replace(/\D/g, '').slice(0, MAX_WHATSAPP_LENGTH))}
        keyboardType="phone-pad"
        maxLength={MAX_WHATSAPP_LENGTH}
        error={errors.whatsapp}
      />
      <Field label="Alamat" value={address} onChangeText={setAddress} multiline />
      <Button icon="check" title={saving ? 'Menyimpan...' : 'Simpan'} onPress={submit} loading={saving} />
    </ScrollView>
  );
}
