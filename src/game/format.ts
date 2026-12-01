const nf = new Intl.NumberFormat('id-ID', { maximumFractionDigits: 1 });
const nf0 = new Intl.NumberFormat('id-ID', { maximumFractionDigits: 0 });

/** Format Rupiah ringkas: Rp 1.500, Rp 25 rb, Rp 1,5 jt, Rp 2,3 M. */
export function rp(n: number): string {
  const v = Math.floor(n);
  if (v < 10_000) return `Rp ${nf0.format(v)}`;
  if (v < 1_000_000) return `Rp ${nf.format(v / 1_000)} rb`;
  if (v < 1_000_000_000) return `Rp ${nf.format(v / 1_000_000)} jt`;
  return `Rp ${nf.format(v / 1_000_000_000)} M`;
}

export function duration(seconds: number): string {
  const h = Math.floor(seconds / 3600);
  const m = Math.floor((seconds % 3600) / 60);
  if (h > 0) return m > 0 ? `${h} jam ${m} menit` : `${h} jam`;
  return `${Math.max(1, m)} menit`;
}
