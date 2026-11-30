import React, { useState } from 'react';
import './EditStatusModal.css';

interface SimpleOrder {
  id: string;
  customer: string;
  status: string;
}

interface EditStatusModalProps {
  order: SimpleOrder;
  onClose: () => void;
  onSave: (id: string, newStatus: string) => void | Promise<void>;
}

const EditStatusModal: React.FC<EditStatusModalProps> = ({ order, onClose, onSave }) => {
  const [status, setStatus] = useState<string>(order.status);

  const [isSaving, setIsSaving] = useState(false);

  const handleSubmit = async (e: React.FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    setIsSaving(true);
    try {
      await onSave(order.id, status);
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-content modal-content--sm" onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h2 className="modal-title">Ubah Status Pesanan</h2>
          <button className="modal-close" onClick={onClose} aria-label="Tutup">
            <svg width="20" height="20" viewBox="0 0 20 20" fill="none">
              <path d="M15 5L5 15M5 5L15 15" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
            </svg>
          </button>
        </div>
        
        <form onSubmit={handleSubmit} className="modal-form">
          <div className="form-group">
            <label className="form-label">ID Pesanan: <span className="order-id-highlight">{order.id}</span></label>
            <label className="form-label">Pelanggan: <span className="font-medium">{order.customer}</span></label>
          </div>
          
          <div className="form-group">
            <label className="form-label">Status Baru</label>
            <select 
              className="form-input" 
              value={status} 
              onChange={(e: React.ChangeEvent<HTMLSelectElement>) => setStatus(e.target.value)}
            >
              <option value="Menunggu">Menunggu</option>
              <option value="Dalam Proses">Dalam Proses</option>
              <option value="Selesai">Selesai</option>
              <option value="Dibatalkan">Dibatalkan</option>
            </select>
          </div>

          <div className="modal-footer">
            <button type="button" className="btn-secondary" onClick={onClose}>Batal</button>
            <button type="submit" className="btn-primary" disabled={isSaving}>{isSaving ? 'Menyimpan...' : 'Simpan Perubahan'}</button>
          </div>
        </form>
      </div>
    </div>
  );
};

export default EditStatusModal;