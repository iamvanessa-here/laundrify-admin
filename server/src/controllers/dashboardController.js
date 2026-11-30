const { dbGet } = require('../middlewares_helpers/sqlite3_helpers');

const getSummary = async (req, res) => {
  try {
    const row = await dbGet(`
      SELECT
        (SELECT COUNT(*) FROM orders WHERE status = 'Dalam Proses') AS activeOrders,
        (SELECT COUNT(*) FROM orders WHERE status = 'Menunggu') AS pendingOrders,
        (SELECT COUNT(*) FROM customers) AS customers,
        (SELECT COALESCE(SUM(amount), 0) FROM orders WHERE status = 'Selesai') AS totalTransactions
    `);

    res.status(200).json({
      success: true,
      message: 'Berhasil mengambil ringkasan dashboard',
      data: row,
    });
  } catch (error) {
    console.error('[getSummary]', error);
    res.status(500).json({ success: false, message: 'Server Error', error: null });
  }
};

module.exports = { getSummary };
