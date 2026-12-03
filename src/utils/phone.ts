export const WHATSAPP_MAX_LENGTH = 13;

/**
 * Hanya menyisakan angka dan membatasi maksimal 13 digit (berlaku untuk ketik maupun paste).
 * Jika nomor sudah penuh lalu disisipi satu digit, nilai lama dipertahankan
 * supaya digit terakhir tidak terdorong keluar.
 */
export const sanitizeWhatsapp = (value: string, previous = ''): string => {
  const digits = value.replace(/\D/g, '');
  if (
    previous.length === WHATSAPP_MAX_LENGTH &&
    digits.length === WHATSAPP_MAX_LENGTH + 1
  ) {
    return previous;
  }
  return digits.slice(0, WHATSAPP_MAX_LENGTH);
};

export const isValidWhatsapp = (value: string): boolean =>
  /^\d+$/.test(value) && value.length <= WHATSAPP_MAX_LENGTH;

export const WHATSAPP_FORMAT_MESSAGE = `Nomor WhatsApp hanya boleh angka, maksimal ${WHATSAPP_MAX_LENGTH} digit`;
