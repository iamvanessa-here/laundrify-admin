import { useToast } from '../ui/Toast/ToastProvider';
import { useRealtime } from '../../hooks/useRealtime';

const EVENTS = [
  'order:created', 'order:updated', 'order:deleted',
  'customer:created', 'customer:updated',
  'service:created', 'service:updated', 'service:deleted',
];

/* Satu-satunya pelanggan event untuk notifikasi; dipasang sekali di root App.
   Aksi milik sendiri sudah memunculkan toast di halaman (isLocal), jadi dilewati agar tidak dobel. */
const RealtimeNotifier = () => {
  const toast = useToast();

  useRealtime(EVENTS, (_event, payload, isLocal) => {
    if (isLocal || !payload?.message) return;
    toast.info(payload.message);
  });

  return null;
};

export default RealtimeNotifier;
