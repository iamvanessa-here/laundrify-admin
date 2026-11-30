import React, { useCallback, useEffect, useState } from 'react';
import Card from '../../components/ui/Card';
import Badge, { BadgeVariant } from '../../components/ui/Badge';
import OrderModal from '../../pages/Pesanan/OrderModal';
import EditStatusModal from '../../pages/Pesanan/EditStatusModal';
import DeleteConfirmModal from '../../pages/Pesanan/DeleteConfirmModal';
import { API_BASE, authHeader } from '../../api/client';
import { markLocalChange } from '../../api/socket';
import { useToast } from '../../components/ui/Toast/ToastProvider';
import { useRealtime } from '../../hooks/useRealtime';
import './Pesanan.css';

const API_URL = `${API_BASE}/orders`;

interface PesananOrder {
  id: string;
  customerId?: string;
  customer: string;
  service: string;
  weight: string;
  date: string;
  status: string;
  amount: string;
  amountRaw?: number;
}

interface ApiOrder {
  id: string;
  customerId?: string;
  customer: string;
  service: string;
  weight?: number | string;
  date: string;
  status: string;
  amount: number | string;
}

const getStatusVariant = (status: string): BadgeVariant => {
  const variants: Record<string, BadgeVariant> = {
    Selesai: 'success',
    'Dalam Proses': 'info',
    Menunggu: 'warning',
    Dibatalkan: 'danger',
  };

  return variants[status] || 'default';
};

const getAmountNumber = (amount: number | string): number => {
  if (typeof amount === 'number') return amount;
  return Number(String(amount).replace(/[^\d]/g, '')) || 0;
};

const formatApiOrder = (order: ApiOrder): PesananOrder => {
  const parsedDate = new Date(`${order.date}T00:00:00`);
  const displayDate = Number.isNaN(parsedDate.getTime())
    ? order.date
    : parsedDate.toLocaleDateString('id-ID', {
        day: '2-digit',
        month: 'short',
        year: 'numeric',
      });

  const weight =
    order.weight !== undefined && order.weight !== null && order.weight !== ''
      ? `${order.weight} kg`
      : '—';

  const amountRaw = getAmountNumber(order.amount);

  return {
    ...order,
    weight,
    date: displayDate,
    amount: `Rp ${amountRaw.toLocaleString('id-ID')}`,
    amountRaw,
  };
};

const Pesanan: React.FC = () => {
  const [orders, setOrders] = useState<PesananOrder[]>([]);
  const [ordersLoading, setOrdersLoading] = useState(true);
  const [ordersError, setOrdersError] = useState('');
  const [isAddModalOpen, setIsAddModalOpen] = useState(false);
  const [editingOrder, setEditingOrder] = useState<PesananOrder | null>(null);
  const [statusFilter, setStatusFilter] = useState('Semua');
  const [searchTerm, setSearchTerm] = useState('');
  const [orderToDelete, setOrderToDelete] = useState<PesananOrder | null>(null);
  const [highlightIds, setHighlightIds] = useState<string[]>([]);
  const toast = useToast();

  const loadOrders = useCallback(async () => {
      try {
        const response = await fetch(API_URL, { headers: authHeader() });
        const result = await response.json();

        if (!response.ok || !result.success) {
          throw new Error(result.message || 'Gagal mengambil pesanan');
        }

        setOrders((result.data || []).map((order: ApiOrder) => formatApiOrder(order)));
        setOrdersError('');
      } catch (error) {
        const message =
          error instanceof Error ? error.message : 'Terjadi kesalahan';
        setOrdersError(message);
      } finally {
        setOrdersLoading(false);
      }
  }, []);

  useEffect(() => {
    loadOrders();
  }, [loadOrders]);

  useRealtime(
    ['order:created', 'order:updated', 'order:deleted'],
    (event, payload, isLocal) => {
      if (isLocal) return;
      loadOrders();
      if (event !== 'order:deleted' && payload?.id) {
        setHighlightIds((cur) => [...cur, payload.id]);
        window.setTimeout(
          () => setHighlightIds((cur) => cur.filter((id) => id !== payload.id)),
          3000
        );
      }
    }
  );

  const handleAddOrder = async (newOrder: PesananOrder) => {
    try {
      const amount =
        newOrder.amountRaw ??
        getAmountNumber(newOrder.amount);

      const weight = Number.parseFloat(
        String(newOrder.weight || '').replace(/[^\d.,]/g, '').replace(',', '.')
      );

      const response = await fetch(API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', ...authHeader() },
        body: JSON.stringify({
          customerId: newOrder.customerId,
          customer: newOrder.customer,
          service: newOrder.service,
          date: newOrder.date,
          status: newOrder.status,
          amount,
          weight: Number.isNaN(weight) ? null : weight,
        }),
      });

      const result = await response.json();

      if (!response.ok || !result.success) {
        throw new Error(result.message || 'Gagal menyimpan pesanan');
      }

      const savedOrder = result.data as ApiOrder;
      markLocalChange(`order:created:${savedOrder.id}`);
      setOrders((current) => [formatApiOrder(savedOrder), ...current]);
      setIsAddModalOpen(false);
      toast.success(result.message || 'Pesanan berhasil dibuat');
    } catch (error) {
      const message =
        error instanceof Error ? error.message : 'Terjadi kesalahan';
      toast.error(`Gagal menyimpan pesanan: ${message}`);
    }
  };

  const handleDeleteClick = (order: PesananOrder) => {
    setOrderToDelete(order);
  };

  const handleConfirmDelete = async () => {
    if (!orderToDelete) return;

    try {
      const response = await fetch(`${API_URL}/${orderToDelete.id}`, {
        method: 'DELETE',
        headers: authHeader(),
      });
      const result = await response.json();

      if (!response.ok || !result.success) {
        throw new Error(result.message || 'Gagal menghapus pesanan');
      }

      markLocalChange(`order:deleted:${orderToDelete.id}`);
      setOrders((current) =>
        current.filter((order) => order.id !== orderToDelete.id)
      );
      setOrderToDelete(null);
      toast.success(result.message || 'Pesanan berhasil dihapus');
    } catch (error) {
      const message =
        error instanceof Error ? error.message : 'Terjadi kesalahan';
      toast.error(`Gagal menghapus pesanan: ${message}`);
    }
  };

  const handleSaveStatus = async (id: string, newStatus: string) => {
    try {
      const response = await fetch(`${API_URL}/${id}`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json', ...authHeader() },
        body: JSON.stringify({ status: newStatus }),
      });

      const result = await response.json();

      if (!response.ok || !result.success) {
        throw new Error(result.message || 'Gagal memperbarui status');
      }

      const updatedOrder = formatApiOrder(result.data as ApiOrder);

      setOrders((current) =>
        current.map((order) => (order.id === id ? updatedOrder : order))
      );
      markLocalChange(`order:updated:${id}`);
      setEditingOrder(null);
      toast.success(result.message || 'Status pesanan berhasil diperbarui');
    } catch (error) {
      const message =
        error instanceof Error ? error.message : 'Terjadi kesalahan';
      toast.error(`Gagal memperbarui status: ${message}`);
    }
  };

  const filteredOrders = orders.filter((order) => {
    const matchesStatus =
      statusFilter === 'Semua' || order.status === statusFilter;
    const matchesSearch =
      order.customer.toLowerCase().includes(searchTerm.toLowerCase()) ||
      order.id.toLowerCase().includes(searchTerm.toLowerCase());

    return matchesStatus && matchesSearch;
  });

  const filterOptions = ['Semua', 'Menunggu', 'Dalam Proses', 'Selesai', 'Dibatalkan'];

  return (
    <div className="pesanan">
      <div className="pesanan__actions">
        <div className="pesanan__search">
          <svg width="18" height="18" viewBox="0 0 18 18" fill="none">
            <circle
              cx="8"
              cy="8"
              r="5.5"
              stroke="currentColor"
              strokeWidth="1.5"
            />
            <path
              d="M12 12L16 16"
              stroke="currentColor"
              strokeWidth="1.5"
              strokeLinecap="round"
            />
          </svg>
          <input
            type="text"
            placeholder="Cari ID pesanan atau nama pelanggan..."
            value={searchTerm}
            onChange={(event: React.ChangeEvent<HTMLInputElement>) =>
              setSearchTerm(event.target.value)
            }
          />
        </div>

        <button
          type="button"
          className="btn-primary"
          onClick={() => setIsAddModalOpen(true)}
        >
          Tambah Pesanan
        </button>
      </div>

      <div className="filter-tabs">
        {filterOptions.map((filter) => (
          <button
            type="button"
            key={filter}
            className={`filter-tab ${
              statusFilter === filter ? 'filter-tab--active' : ''
            }`}
            onClick={() => setStatusFilter(filter)}
          >
            {filter}
          </button>
        ))}
      </div>

      {ordersError && (
        <p role="alert">Gagal memuat pesanan: {ordersError}</p>
      )}

      <Card className="pesanan__table-card" padding="md">
        <div className="table-header">
          <span className="table-count">
            {ordersLoading
              ? <><span className="spinner" />Memuat pesanan...</>
              : `Menampilkan ${filteredOrders.length} pesanan`}
          </span>
        </div>

        {!ordersLoading && filteredOrders.length > 0 ? (
          <div className="table-wrapper">
            <table className="data-table">
              <thead>
                <tr>
                  <th>ID Pesanan</th>
                  <th>Pelanggan</th>
                  <th>Layanan</th>
                  <th>Berat</th>
                  <th>Tanggal</th>
                  <th>Status</th>
                  <th>Total</th>
                  <th>Aksi</th>
                </tr>
              </thead>
              <tbody>
                {filteredOrders.map((order) => (
                  <tr
                    key={order.id}
                    className={highlightIds.includes(order.id) ? 'row-highlight' : ''}
                  >
                    <td>
                      <span className="order-id">{order.id}</span>
                    </td>
                    <td className="font-medium">{order.customer}</td>
                    <td>{order.service}</td>
                    <td>{order.weight}</td>
                    <td className="text-muted">{order.date}</td>
                    <td>
                      <Badge variant={getStatusVariant(order.status)}>
                        {order.status}
                      </Badge>
                    </td>
                    <td className="font-medium">{order.amount}</td>
                    <td>
                      <div className="action-buttons">
                        <button
                          type="button"
                          className="btn-icon"
                          title="Edit Status"
                          onClick={() => setEditingOrder(order)}
                        >
                          Edit
                        </button>
                        <button
                          type="button"
                          className="btn-icon btn-icon--danger"
                          title="Hapus Pesanan"
                          onClick={() => handleDeleteClick(order)}
                        >
                          Hapus
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          !ordersLoading && (
            <div className="empty-state">
              <p className="empty-state__text">
                {searchTerm.trim()
                  ? `Tidak ada pesanan yang cocok dengan pencarian "${searchTerm}" dan status "${statusFilter}".`
                  : statusFilter === 'Semua'
                    ? 'Belum ada pesanan.'
                    : `Belum ada pesanan dengan status "${statusFilter}".`}
              </p>
            </div>
          )
        )}
      </Card>

      {isAddModalOpen && (
        <OrderModal
          onClose={() => setIsAddModalOpen(false)}
          onAdd={handleAddOrder}
        />
      )}

      {editingOrder && (
        <EditStatusModal
          order={editingOrder}
          onClose={() => setEditingOrder(null)}
          onSave={handleSaveStatus}
        />
      )}

      <DeleteConfirmModal
        isOpen={!!orderToDelete}
        itemName={orderToDelete?.id || ''}
        onClose={() => setOrderToDelete(null)}
        onConfirm={handleConfirmDelete}
      />
    </div>
  );
};

export default Pesanan;
