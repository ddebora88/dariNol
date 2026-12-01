# Dari Nol 🛒

Game simulasi usaha kecil yang santai. Mulai dari **gerobak gorengan**, tumbuh jadi warung, rumah makan, sampai jaringan cabang. Tidak ada kalah, tidak ada gacha, tidak ada iklan paksa.

Dibuat untuk HP kelas menengah ke bawah: seluruh game **±19 KB gzip**, bisa dimainkan **offline** (PWA), dan tersimpan otomatis di perangkat.

## Cara main

- **Ketuk pelanggan** untuk memasak pesanannya. Layani cepat = **tip** sampai 50% harga. Pelanggan yang bosan menunggu cuma pergi, tanpa denda.
- Pakai uang untuk **upgrade** (alat masak, bumbu, meja, karyawan) dan **membuka resep** baru.
- Naik **tahap** lewat omzet: Gerobak → Warung Tenda → Warung Permanen → Rumah Makan → Jaringan Cabang.
- **Karyawan** (tahap 3) melayani otomatis dan tetap berjualan saat game ditutup (hasil idle, maks. 4 jam).
- Kenali **pelanggan langganan** dan buka cerita mereka. Selesaikan **misi harian** untuk Bintang.

## Event musiman

Event muncul **otomatis** mengikuti kalender Hijriah (tanggalnya dihitung dengan `Intl`, jadi tidak perlu diubah tiap tahun) dan berakhir sendiri. Progres dan hadiah dihitung per tahun.

| | 🌙 Ramadan (bulan 9) | 🎆 Lebaran (1–7 Syawal) |
| --- | --- | --- |
| Menu | Kolak, Es Cendol, Es Buah (gratis, semua tahap) | Ketupat Opor, Nastar, Lapis Legit (gratis, semua tahap) |
| Aturan khusus | **Ngabuburit**: tiap ±3 menit, 45 detik pelanggan datang 2× lebih cepat, lalu **bonus buka puasa** 25% dari laba rush | **THR**: tip 2× lebih besar, 1 meja tambahan, pelanggan lebih sering |
| Karakter | Pak Haji Soleh (takmir masjid) | Mas Bayu (perantau pulang kampung) |
| Hadiah | 5 milestone sajian terjual, termasuk tema **Malam Ramadan** (hadiah saja, tidak bisa dibeli) | 4 milestone sajian terjual, termasuk tema Lebaran |

Hadiah yang tercapai tapi belum diambil diberikan otomatis saat event berakhir, jadi pemain yang tidak sempat membuka game tidak rugi.

Untuk mencoba di luar musimnya, tambahkan parameter di alamat: `?event=ramadan`, `?event=lebaran`, atau `?event=off`. Progres mode pratinjau disimpan terpisah dari event sungguhan, tapi hadiahnya tetap masuk ke save.

> Awal Ramadan dan Idul Fitri di Indonesia ditetapkan lewat sidang isbat dan bisa berbeda satu hari dari kalender Umm al-Qura yang dipakai `Intl`. Selisih satu hari dianggap wajar untuk sebuah event game.

## Audio

Seluruh suara **disintesis langsung di browser** (Web Audio API), tanpa berkas audio. Hasilnya tidak menambah ukuran unduhan dan tidak ada soal lisensi.

- **Efek suara:** ketukan memasak (nadanya naik tiap ketukan), bunyi koin saat pesanan selesai (lebih meriah kalau dapat tip), lonceng pelanggan datang, pembelian, hadiah, cerita baru, naik tahap, dan lainnya.
- **Musik latar** prosedural: melodi pentatonik yang selalu berbeda, dengan bas, ketukan lembut, dan tick mirip kentongan. Temanya berganti mengikuti event: **biasa** (84 bpm), **Ramadan** (68 bpm, tanpa perkusi, lebih teduh), **Lebaran** (104 bpm, ceria).
- **Event:** jam ngabuburit dibuka dengan pukulan **bedug**, dan berakhir dengan gong lembut. Sengaja tidak meniru azan atau takbir.
- **Kontrol:** tombol 🔊 di pojok atas mematikan/menyalakan semua suara, dan ⚙️ Pengaturan punya sakelar terpisah untuk efek suara dan musik. Pilihan tersimpan di perangkat.
- Browser baru mengizinkan suara setelah pemain menyentuh layar, jadi audio mulai pada ketukan pertama. Suara berhenti otomatis saat tab disembunyikan.

Semua suara melewati kompresor, jadi tidak pecah walau banyak yang berbunyi bersamaan. Nada dan nuansa ada di `src/audio/sfx.ts` (efek) dan `src/audio/music.ts` (tema musik, tempo, tangga nada).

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
src/game/engine.ts   Logika game murni (tanpa DOM): ekonomi, pelanggan, idle, misi, event
src/game/season.ts   Deteksi Ramadan/Lebaran dari kalender Hijriah
src/game/state.ts    Bentuk data, simpan/muat, migrasi save lama
src/game/engine.test.ts  Tes unit + simulasi bot untuk menjaga kurva progres
src/ui/ui.ts         Tampilan (DOM tanpa framework)
src/ads.ts           Antarmuka iklan berhadiah (saat ini SIMULASI)
src/audio/           Efek suara dan musik latar (sintesis Web Audio) + pengelola
src/audio/music.test.ts  Tes pembangkit musik dan preferensi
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
- **Kota cabang** (tahap 5) dan event musiman lain (17-an, Harbolnas, musim hujan).
- Cadangan cloud dan terjemahan bahasa Inggris.
- **Audio belum didengarkan manusia.** Sintesis suara diverifikasi lewat tes dan analisis sinyal (tidak pecah, tidak senyap, tidak terpotong), tapi nada, volume, dan nuansanya perlu didengar dan disetel langsung di `sfx.ts` dan `music.ts`.
- Karakter pelanggan baru ada 8 (6 tetap + 2 event) dari rencana ±12.
