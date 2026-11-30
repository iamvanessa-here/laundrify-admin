require('dotenv').config();

const http = require('http');
const os = require('os');
const express = require('express');
const cors = require('cors');
const { initializeDatabase } = require('./src/config/database');
const realtime = require('./src/realtime');

const { requireAuth } = require('./src/middlewares_helpers/authMiddleware');
const authRoutes = require('./src/routes/authRoutes');
const testRoutes = require('./src/routes/test');
const productRoutes = require('./src/routes/productRoutes');
const orderRoutes = require('./src/routes/orderRoutes');
const customerRoutes = require('./src/routes/customerRoutes');
const serviceRoutes = require('./src/routes/serviceRoutes');
const dashboardRoutes = require('./src/routes/dashboardRoutes');

const app = express();
const PORT = process.env.PORT || 3001;
const HOST = process.env.HOST || '0.0.0.0';
const CORS_ORIGIN = process.env.CORS_ORIGIN || '*';

/* Middleware */
app.use(cors({ origin: CORS_ORIGIN }));
app.use(express.json());
app.use(express.urlencoded({ extended: true }));

/* Root route */
app.get('/', (req, res) => {
  res.json({
    message: '🚀 Laundrify API is running',
    note: '/api/v1 adalah kontrak resmi; /api adalah alias yang sama untuk web.',
    endpoints: {
      'POST   /api/v1/auth/login': 'Login dengan username dan password',
      'POST   /api/v1/auth/logout': 'Logout dengan Bearer token',

      'GET    /api/v1/dashboard/summary': 'Ringkasan dashboard',

      'GET    /api/v1/products': 'Ambil semua produk',
      'GET    /api/v1/products/:id': 'Ambil produk berdasarkan ID',
      'POST   /api/v1/products': 'Buat produk baru',
      'POST   /api/v1/products/bulk': 'Buat beberapa produk',
      'PUT    /api/v1/products/:id': 'Update produk',
      'DELETE /api/v1/products/:id': 'Hapus produk',

      'GET    /api/v1/orders?status=&q=': 'Ambil pesanan (filter opsional)',
      'POST   /api/v1/orders': 'Buat pesanan baru',
      'PUT    /api/v1/orders/:id': 'Update status pesanan',
      'DELETE /api/v1/orders/:id': 'Hapus pesanan',

      'GET    /api/v1/customers': 'Ambil semua pelanggan',
      'POST   /api/v1/customers': 'Buat pelanggan baru',
      'PUT    /api/v1/customers/:id': 'Update data pelanggan',

      'GET    /api/v1/services': 'Ambil semua layanan',
      'GET    /api/v1/services/:id': 'Ambil layanan berdasarkan ID',
      'POST   /api/v1/services': 'Buat layanan baru',
      'PUT    /api/v1/services/:id': 'Update layanan',
      'DELETE /api/v1/services/:id': 'Hapus layanan',
    },
    realtime:
      'Socket.IO di host yang sama; kirim { auth: { token } } saat handshake. ' +
      'Event: order|customer|service : created|updated|deleted',
  });
});

/* Satu router dipasang di /api dan /api/v1 */
const api = express.Router();

/* Routes publik */
api.use('/auth', authRoutes);
api.use('/test', testRoutes);

/* Routes yang memerlukan token login */
api.use('/dashboard', requireAuth, dashboardRoutes);
api.use('/products', requireAuth, productRoutes);
api.use('/orders', requireAuth, orderRoutes);
api.use('/customers', requireAuth, customerRoutes);
api.use('/services', requireAuth, serviceRoutes);

app.use('/api/v1', api);
app.use('/api', api);

/* 404 */
app.use((req, res) => {
  res.status(404).json({
    success: false,
    message: 'Endpoint tidak ditemukan',
  });
});

const lanAddresses = () =>
  Object.values(os.networkInterfaces())
    .flat()
    .filter((i) => i && i.family === 'IPv4' && !i.internal)
    .map((i) => i.address);

/* Start server */
(async () => {
  try {
    await initializeDatabase();

    const httpServer = http.createServer(app);
    realtime.init(httpServer, CORS_ORIGIN);

    httpServer.listen(PORT, HOST, () => {
      console.log(`🚀 Server: http://localhost:${PORT}`);
      lanAddresses().forEach((ip) =>
        console.log(`🌐 LAN:    http://${ip}:${PORT}`)
      );
    });
  } catch (error) {
    console.error('Gagal menginisialisasi database:', error);
    process.exit(1);
  }
})();
