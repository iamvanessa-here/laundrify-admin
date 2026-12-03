export type OrderStatus = 'Menunggu' | 'Dalam Proses' | 'Selesai' | 'Dibatalkan';
export const ORDER_STATUSES: OrderStatus[] = ['Menunggu', 'Dalam Proses', 'Selesai', 'Dibatalkan'];
// Saat membuat pesanan hanya dua status ini; semua status hanya saat mengubah pesanan yang ada.
export const CREATE_STATUSES: OrderStatus[] = ['Menunggu', 'Dalam Proses'];

export interface Order {
  id: string;
  customerId: string;
  customer: string;
  service: string;
  date: string;
  status: OrderStatus;
  amount: number;
  weight: number;
}

export interface Customer {
  id: string;
  name: string;
  email: string;
  whatsapp: string;
  address?: string;
  regDate?: string;
}

export interface Service {
  id: number;
  name: string;
  description?: string;
  price: number;
  unit: string;
  category: string;
  processingTime: string;
  minOrder: number;
  status: 'Aktif' | 'Nonaktif';
  isPopular?: boolean;
}

export const rupiah = (n: number) => `Rp ${Number(n || 0).toLocaleString('id-ID')}`;
