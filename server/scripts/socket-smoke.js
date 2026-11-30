/* Uji: 3 klien socket terhubung, buat pelanggan+pesanan via REST, semua harus menerima event.
   Pakai: BASE_URL=http://localhost:3001 node scripts/socket-smoke.js */
const { io } = require('socket.io-client');

const BASE = process.env.BASE_URL || 'http://localhost:3001';
const api = (path, opts = {}, token) =>
  fetch(`${BASE}/api/v1${path}`, {
    ...opts,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
  }).then((r) => r.json());

(async () => {
  const login = await api('/auth/login', {
    method: 'POST',
    body: JSON.stringify({
      username: process.env.ADMIN_USERNAME || 'admin',
      password: process.env.ADMIN_PASSWORD || 'admin123',
    }),
  });
  const token = login.data.token;

  /* token salah harus ditolak */
  await new Promise((resolve, reject) => {
    const bad = io(BASE, { auth: { token: 'salah' }, reconnection: false });
    bad.on('connect_error', () => { bad.close(); resolve(); });
    bad.on('connect', () => reject(new Error('Token salah seharusnya ditolak')));
  });
  console.log('✔ handshake token salah ditolak');

  const clients = ['web', 'mobile', 'desktop'].map((name) => {
    const socket = io(BASE, { auth: { token } });
    const got = new Promise((resolve) =>
      socket.on('order:created', (o) => resolve({ name, id: o.id }))
    );
    const ready = new Promise((resolve) => socket.on('connect', resolve));
    return { socket, got, ready };
  });
  await Promise.all(clients.map((c) => c.ready));

  const stamp = Date.now();
  const cust = await api('/customers', {
    method: 'POST',
    body: JSON.stringify({
      name: `Smoke ${stamp}`, email: `smoke${stamp}@test.id`, whatsapp: `08${stamp}`, address: '-',
    }),
  }, token);
  const order = await api('/orders', {
    method: 'POST',
    body: JSON.stringify({
      customerId: cust.data.id, customer: cust.data.name, service: 'Cuci Setrika',
      date: new Date().toISOString().slice(0, 10), status: 'Menunggu', amount: 24000, weight: 3,
    }),
  }, token);

  const results = await Promise.race([
    Promise.all(clients.map((c) => c.got)),
    new Promise((_, rej) => setTimeout(() => rej(new Error('Timeout menunggu event')), 5000)),
  ]);
  results.forEach((r) => console.log(`✔ ${r.name} menerima order:created ${r.id}`));

  await api(`/orders/${order.data.id}`, { method: 'DELETE' }, token);
  clients.forEach((c) => c.socket.close());
  console.log('OK');
  setTimeout(() => process.exit(0), 200);
})().catch((e) => { console.error('GAGAL:', e.message); process.exit(1); });
