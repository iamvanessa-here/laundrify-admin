# Laundrify

Laundrify adalah aplikasi pengelolaan laundry yang memudahkan admin dalam mengelola pesanan, pelanggan, dan layanan. Proyek ini tersedia dalam beberapa tampilan agar dapat digunakan dari browser, ponsel, maupun aplikasi desktop.

## Yang Dapat Dilakukan

- Melihat dan mengatur pesanan laundry
- Menambahkan serta mengubah data pelanggan
- Mengelola daftar layanan laundry
- Melihat perubahan data secara langsung melalui notifikasi realtime
- Mengakses aplikasi melalui web, mobile, atau desktop

## Bagian Proyek

| Bagian | Keterangan |
| --- | --- |
| `laundrify-admin/` | Kode utama dashboard, aplikasi mobile, desktop, dan server |
| `laundrify-admin/src/` | Dashboard admin berbasis React |
| `laundrify-admin/mobile/` | Aplikasi mobile berbasis React Native dan Expo |
| `laundrify-admin/desktop/` | Aplikasi desktop berbasis Windows Forms |
| `laundrify-admin/server/` | Server API dan penyimpanan data SQLite |

## Menjalankan Proyek

Mulai server terlebih dahulu:

```bash
cd laundrify-admin/server
npm install
cp .env.example .env
npm run dev
```

Server akan berjalan di `http://localhost:3001`.

Kemudian jalankan dashboard web:

```bash
cd laundrify-admin
npm install
npm start
```

Dashboard akan terbuka di `http://localhost:3000`.

Untuk aplikasi mobile:

```bash
cd laundrify-admin/mobile
npm install
cp .env.example .env
npm start
```

Untuk aplikasi desktop, buka `laundrify-admin/desktop/LaundrifyDesktop.csproj` menggunakan Visual Studio atau jalankan melalui Visual Studio dengan server Laundrify aktif.

## Teknologi

- React.js
- React Native dan Expo
- Node.js dan Express
- SQLite
- Socket.IO
- Windows Forms dan .NET
