const authModel = require('./models/authModel');

let io = null;

/* Pasang Socket.IO; handshake wajib membawa token login yang valid. */
const init = (server, corsOrigin = '*') => {
  const { Server } = require('socket.io');
  io = new Server(server, { cors: { origin: corsOrigin } });

  io.use((socket, next) => {
    const token = socket.handshake.auth && socket.handshake.auth.token;
    if (!token || !authModel.isValidToken(token)) {
      return next(new Error('Token tidak valid'));
    }
    next();
  });

  io.on('connection', (socket) => {
    console.log(`🔌 Socket terhubung: ${socket.id}`);
    socket.on('disconnect', () => console.log(`🔌 Socket putus: ${socket.id}`));
  });

  return io;
};

/* Kirim event ke semua klien; aman dipanggil sebelum init.
   Payload = data record + field `message` yang siap ditampilkan sebagai notifikasi. */
const emit = (event, payload, message) => {
  if (io) io.emit(event, { ...payload, message });
};

module.exports = { init, emit };
