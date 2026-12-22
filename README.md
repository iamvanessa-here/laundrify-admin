# Laundrify

Laundrify adalah aplikasi pengelolaan laundry yang memudahkan admin dalam mengatur pesanan, pelanggan, dan layanan. Proyek ini dapat digunakan melalui dashboard web, aplikasi mobile, atau aplikasi desktop.

## Fitur Utama

- Login admin
- Pengelolaan pesanan laundry
- Pengelolaan data pelanggan
- Pengelolaan layanan laundry
- Pembaruan data secara realtime
- Tampilan responsif untuk berbagai ukuran layar

## Bagian Aplikasi

- `src/` — Dashboard web berbasis React
- `mobile/` — Aplikasi mobile berbasis React Native dan Expo
- `desktop/` — Aplikasi desktop Windows
- `server/` — Server API Express dan database SQLite

## Menjalankan dengan Cepat

### 1. Jalankan Server

```bash
cd server
npm install
cp .env.example .env
npm run dev
```

Server berjalan di `http://localhost:3001`.

### 2. Jalankan Dashboard Web

```bash
npm install
npm start
```

Dashboard berjalan di `http://localhost:3000`.

### 3. Jalankan Aplikasi Mobile

```bash
cd mobile
npm install
cp .env.example .env
npm start
```

Sesuaikan alamat server pada `.env` mobile agar bisa diakses dari perangkat atau emulator.

### 4. Jalankan Aplikasi Desktop

Buka `desktop/LaundrifyDesktop.csproj` menggunakan Visual Studio, lalu jalankan aplikasinya. Pastikan server Laundrify sudah berjalan.

## Konfigurasi

- `.env.example` pada folder utama berisi alamat API untuk dashboard web.
- `server/.env.example` berisi port, alamat server, CORS, dan akun admin.
- `mobile/.env.example` berisi alamat API untuk aplikasi mobile.

Untuk pengembangan lokal, akun admin default dapat dilihat pada `server/.env.example`. Jangan gunakan akun default tersebut pada lingkungan produksi.

## Teknologi

- React.js
- React Native dan Expo
- Node.js dan Express
- SQLite
- Socket.IO
- Windows Forms dan .NET