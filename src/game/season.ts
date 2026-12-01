import type { SeasonId } from './config';

/**
 * Event musiman mengikuti kalender Hijriah, jadi tanggalnya bergeser sekitar 11 hari tiap tahun.
 * Kita memakai Intl (kalender Umm al-Qura) sehingga tidak perlu tabel tanggal yang dirawat manual.
 *
 * Catatan akurasi: pemerintah Indonesia menetapkan awal Ramadan dan Idul Fitri lewat sidang isbat,
 * dan hasilnya bisa berbeda satu hari dari kalender Umm al-Qura. Selisih satu hari dianggap wajar
 * untuk sebuah event dalam game.
 */

export interface Hijri {
  y: number;
  m: number; // 1–12 (9 = Ramadan, 10 = Syawal)
  d: number;
}

export const RAMADAN_MONTH = 9;
export const SYAWAL_MONTH = 10;
/** Lebaran dirayakan selama 7 hari pertama Syawal. */
export const LEBARAN_DAYS = 7;

let fmt: Intl.DateTimeFormat | null | undefined;

function formatter(): Intl.DateTimeFormat | null {
  if (fmt !== undefined) return fmt;
  try {
    const f = new Intl.DateTimeFormat('en-u-ca-islamic-umalqura-nu-latn', {
      year: 'numeric',
      month: 'numeric',
      day: 'numeric',
    });
    // Mesin tanpa data kalender Hijriah diam-diam jatuh ke Masehi; tolak kasus itu.
    fmt = f.resolvedOptions().calendar.startsWith('islamic') ? f : null;
  } catch {
    fmt = null;
  }
  return fmt;
}

export function hijriDate(ms: number): Hijri | null {
  const f = formatter();
  if (!f) return null;
  const parts = f.formatToParts(new Date(ms));
  const get = (t: string) => Number(parts.find((p) => p.type === t)?.value);
  const y = get('year');
  const m = get('month');
  const d = get('day');
  return Number.isFinite(y) && Number.isFinite(m) && Number.isFinite(d) ? { y, m, d } : null;
}

export function seasonAt(ms: number): SeasonId | null {
  const h = hijriDate(ms);
  if (!h) return null;
  if (h.m === RAMADAN_MONTH) return 'ramadan';
  if (h.m === SYAWAL_MONTH && h.d <= LEBARAN_DAYS) return 'lebaran';
  return null;
}

/** Kunci progres event per tahun Hijriah, mis. "ramadan-1448". */
export function seasonKey(season: SeasonId, ms: number): string {
  const h = hijriDate(ms);
  return `${season}-${h ? h.y : 'x'}`;
}
