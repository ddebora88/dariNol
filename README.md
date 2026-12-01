# Dari Nol 🛒

Game simulasi usaha kecil yang santai. Mulai dari **gerobak gorengan**, tumbuh jadi warung, rumah makan, sampai jaringan cabang. Tidak ada kalah, tidak ada gacha, tidak ada iklan paksa.

Dibuat untuk HP kelas menengah ke bawah: seluruh game **±12 KB gzip**, bisa dimainkan **offline** (PWA), dan tersimpan otomatis di perangkat.

## Cara main

- **Ketuk pelanggan** untuk memasak pesanannya. Layani cepat = **tip** sampai 50% harga. Pelanggan yang bosan menunggu cuma pergi, tanpa denda.
- Pakai uang untuk **upgrade** (alat masak, bumbu, meja, karyawan) dan **membuka resep** baru.
- Naik **tahap** lewat omzet: Gerobak → Warung Tenda → Warung Permanen → Rumah Makan → Jaringan Cabang.
- **Karyawan** (tahap 3) melayani otomatis dan tetap berjualan saat game ditutup (hasil idle, maks. 4 jam).
- Kenali **pelanggan langganan** dan buka cerita mereka. Selesaikan **misi harian** untuk Bintang.

## Menjalankan

Butuh Node.js 20+.

```bash
npm install
npm run dev        # server pengembangan
npm test           # tes mesin game + simulasi bot
npm run build      # hasil build ada di dist/
npm run preview    # coba hasil build
```

Hasil build memakai path relatif, jadi `dist/` bisa di-host di mana saja (GitHub Pages, itch.io, Netlify). Untuk GitHub Pages: aktifkan *Settings → Pages → Source: GitHub Actions*, lalu jalankan workflow **Deploy ke GitHub Pages** dari tab Actions.

## Struktur

```
src/game/config.ts   Semua data dan angka keseimbangan (tahap, menu, upgrade, pelanggan, tema, misi)
src/game/engine.ts   Logika game murni (tanpa DOM): ekonomi, pelanggan, idle, misi
src/game/state.ts    Bentuk data, simpan/muat, migrasi save lama
src/game/engine.test.ts  Tes unit + simulasi bot untuk menjaga kurva progres
src/ui/ui.ts         Tampilan (DOM tanpa framework)
src/ads.ts           Antarmuka iklan berhadiah (saat ini SIMULASI)
public/sw.js         Service worker untuk mode offline
```

## Mengubah keseimbangan

Semua angka ada di `src/game/config.ts`. Setelah mengubahnya, jalankan `npm test`: tes simulasi bot mencetak menit yang dibutuhkan untuk mencapai tiap tahap dan akan gagal kalau tahap 2 atau 3 menjadi terlalu cepat atau terlalu lambat. Angka saat ini adalah titik awal untuk di-playtest, bukan hasil tuning akhir.

| Hal | Nilai awal |
| --- | --- |
| Margin menu | 40–60% dari harga jual |
| Biaya upgrade | ×1,15 per level |
| Harga jual per level bumbu | ×1,10 |
| Hasil idle | 30% dari bermain aktif, maks. 4 jam (bisa +4 jam dengan Bintang) |
| Iklan berhadiah | maks. 10 per hari, selalu opsional |

## Yang belum ada

- **Iklan sungguhan.** `src/ads.ts` hanya simulasi. Untuk Android, bungkus dengan [Capacitor](https://capacitorjs.com/) dan ganti `showRewardedAd` dengan AdMob.
- **Pembelian dalam game** (hapus iklan, paket dekorasi, kartu bulanan) dan Google Play Billing.
- **Kota cabang** (tahap 5) dan **event musiman** (Ramadan, Lebaran, 17-an).
- **Audio**, cadangan cloud, dan terjemahan bahasa Inggris.
- Karakter pelanggan baru ada 6 dari rencana ±12.
