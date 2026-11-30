/* Uji: setiap create/update/delete mengirim event dengan field `message`. Pakai: BASE_URL=... node scripts/check-messages.js */
const { io } = require('socket.io-client');
const BASE = process.env.BASE_URL || 'http://localhost:3001';
const api = (p, o = {}, t) => fetch(`${BASE}/api/v1${p}`, { ...o, headers: { 'Content-Type': 'application/json', ...(t ? { Authorization: `Bearer ${t}` } : {}) } }).then((r) => r.json());
(async () => {
  const { data: { token } } = await api('/auth/login', { method: 'POST', body: JSON.stringify({ username: process.env.ADMIN_USERNAME || 'admin', password: process.env.ADMIN_PASSWORD || 'admin123' }) });
  const s = io(BASE, { auth: { token } });
  await new Promise((r) => s.on('connect', r));
  const got = [];
  ['order:created', 'order:updated', 'order:deleted', 'customer:created', 'customer:updated', 'service:created', 'service:updated', 'service:deleted']
    .forEach((ev) => s.on(ev, (p) => got.push(`${ev} -> ${p.message}`)));
  const j = (b) => JSON.stringify(b);
  const t = Date.now();
  const c = (await api('/customers', { method: 'POST', body: j({ name: `Vanessa ${t}`, email: `v${t}@t.id`, whatsapp: `08${t}`, address: '-' }) }, token)).data;
  await api(`/customers/${c.id}`, { method: 'PUT', body: j({ name: c.name, email: c.email, whatsapp: c.whatsapp, address: 'x' }) }, token);
  const o = (await api('/orders', { method: 'POST', body: j({ customerId: c.id, customer: c.name, service: 'Cuci Setrika', date: '2026-01-01', status: 'Menunggu', amount: 1, weight: 1 }) }, token)).data;
  await api(`/orders/${o.id}`, { method: 'PUT', body: j({ status: 'Selesai' }) }, token);
  await api(`/orders/${o.id}`, { method: 'DELETE' }, token);
  const sv = (await api('/services', { method: 'POST', body: j({ name: `Tes ${t}`, price: 1, unit: 'kg', category: 'Laundry kiloan', processingTime: '1 hari', minOrder: 1, status: 'Aktif' }) }, token)).data;
  await api(`/services/${sv.id}`, { method: 'PUT', body: j({ ...sv, name: `Tes2 ${t}` }) }, token);
  await api(`/services/${sv.id}`, { method: 'DELETE' }, token);
  setTimeout(() => { got.forEach((g) => console.log(g)); console.log(got.length === 8 ? 'OK 8/8' : `GAGAL ${got.length}/8`); process.exit(got.length === 8 ? 0 : 1); }, 800);
})();
