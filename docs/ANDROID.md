# Rilis Android (Play Store)

Panduan ini untuk membuat **Android App Bundle (.aab)** dan menyiapkan Play Console. Semua langkah build **belum diuji** karena lingkungan pengembangan tidak punya Unity Editor maupun Android SDK; ikuti sebagai titik awal dan koreksi bila ada yang berbeda.

## 1. Syarat teknis Play Store

| Syarat | Pengaturan di project ini |
| --- | --- |
| Format unggahan: **AAB** | `EditorUserBuildSettings.buildAppBundle = true` (diatur otomatis) |
| **64-bit** (ARM64) | IL2CPP + ARM64 (diatur otomatis) |
| **Target API 36** (Android 16) untuk aplikasi baru dan update sejak 31 Agu 2026 | `targetSdkVersion = Auto` memakai API tertinggi yang terpasang. **Pastikan Android SDK API 36 terpasang** lalu cek di *Project Settings → Player → Android → Other Settings → Target API Level*. Cek persyaratan terbaru di [dokumentasi Google](https://developer.android.com/google/play/requirements/target-sdk) karena angkanya naik tiap tahun |
| ID aplikasi permanen | `io.github.ddebora88.darinol`. **Tidak bisa diganti setelah unggahan pertama.** Ubah di `Assets/Editor/ProjectSetup.cs` (`AppId`) kalau ingin domain lain, sebelum unggahan pertama |
| Penandatanganan | Lihat bagian 3 |

## 2. Membuat build

**Dari editor:** menu **Dari Nol → Build → Android App Bundle (.aab)**. Hasil: `Build/Android/DariNol.aab`.

**Dari baris perintah / CI** (Unity terpasang):

```bash
export ANDROID_KEYSTORE_PATH=/jalur/ke/upload.keystore
export ANDROID_KEYSTORE_PASSWORD=...
export ANDROID_KEY_ALIAS=upload
export ANDROID_KEY_PASSWORD=...
export APP_VERSION=1.0.0
Unity -batchmode -quit -projectPath . -buildTarget Android \
  -executeMethod DariNol.EditorTools.BuildScript.BuildAndroid -logFile -
```

Skrip keluar dengan kode 1 jika build gagal. Tanpa `ANDROID_KEYSTORE_PATH`, hasilnya **tidak ditandatangani rilis** dan tidak bisa diunggah.

### Versi

`versionName` = `APP_VERSION` (atau *Version* di Player Settings). `versionCode` dihitung `mayor×10000 + minor×100 + patch` (`0.1.0` → 100, `1.0.0` → 10000, `1.2.3` → 10203). Kode ini **harus selalu naik** di setiap unggahan; unggahan ulang setelah ditolak butuh versi baru.

## 3. Penandatanganan

Gunakan **Play App Signing** (bawaan Play Console): kamu hanya menyimpan *upload key*, dan Google menyimpan kunci tanda tangan aplikasi.

```bash
keytool -genkeypair -v -keystore upload.keystore -alias upload \
  -keyalg RSA -keysize 2048 -validity 10000
```

- **Simpan `upload.keystore` dan sandinya di tempat aman yang berbeda dari repo.** Kehilangannya berarti harus mengajukan reset kunci ke Google.
- `.gitignore` sudah menolak `*.keystore`, `*.jks`, dan `keystore.properties`. Jangan melonggarkannya.
- Kredensial hanya lewat variabel lingkungan (bagian 2) atau rahasia CI.

## 4. Iklan AdMob (opsional)

Tanpa SDK iklan, game memakai **iklan simulasi** (layar hitung mundur) dan semuanya tetap berjalan, jadi bisa dirilis tanpa iklan. Untuk iklan sungguhan:

1. Buat akun dan aplikasi di AdMob, lalu satu unit iklan **Rewarded**.
2. Pasang *Google Mobile Ads Unity Plugin* (lewat `.unitypackage` resmi atau UPM, sesuai [panduan Google](https://developers.google.com/admob/unity/quick-start)).
3. Isi **App ID** AdMob di *Assets → Google Mobile Ads → Settings*.
4. Tambahkan scripting define **`GOOGLE_MOBILE_ADS`** di *Player → Other Settings → Scripting Define Symbols* (Android).
5. Isi `AdConfig.RewardedAndroid` di `Assets/Scripts/App/Ads.cs` dengan ID unit iklan milikmu. Selama kosong, dipakai **ID uji Google** (tidak menghasilkan uang, dan Pengaturan menampilkan "mode iklan uji").
6. **Pemain Eropa**: tambahkan permintaan persetujuan (UMP/*ConsentInformation*) sebelum iklan tampil. Belum ada di kode.

`AdMobAdService` **belum diuji**: ditulis dari dokumentasi tanpa SDK terpasang. Uji dulu dengan ID uji di perangkat sungguhan sebelum merilis.

## 5. Daftar periksa Play Console

- [ ] **Akun pengembang** dan verifikasinya. Akun pribadi baru biasanya wajib menjalankan *closed testing* dengan sejumlah penguji selama beberapa minggu sebelum bisa merilis ke produksi; **cek syarat terbaru di Play Console**, aturan ini berubah.
- [ ] **Halaman toko**: judul (maks. 30 karakter), deskripsi singkat (maks. 80), deskripsi lengkap, ikon **512×512** (siap di `store/icon-512.png`), *feature graphic* 1024×500, minimal 2 tangkapan layar ponsel (ambil dari perangkat atau emulator).
- [ ] **Kebijakan privasi** (URL publik). Wajib bila ada iklan, karena AdMob memakai Advertising ID. Tulis sendiri dengan kontak yang benar; jangan menyalin dari game lain.
- [ ] **Keamanan data (Data safety)**: tanpa iklan, game ini tidak mengirim data apa pun (simpanan hanya di perangkat). Dengan AdMob, deklarasikan *Advertising ID* dan data penggunaan yang dikumpulkan SDK iklan sesuai dokumentasi AdMob.
- [ ] **Iklan**: centang "Berisi iklan" hanya jika AdMob dipasang.
- [ ] **Peringkat konten**: isi kuesioner (game ini tanpa kekerasan, tanpa judi, tanpa pembelian dalam aplikasi).
- [ ] **Target audiens**: pilih dengan jujur. Jika menyasar anak-anak, ada aturan iklan dan data yang jauh lebih ketat.
- [ ] **Izin**: build memakai `INTERNET` dan, jika AdMob, `AD_ID`; deklarasikan sesuai.
- [ ] **Unggah AAB** ke jalur *Internal testing* dulu, uji di perangkat, baru naikkan ke jalur berikutnya.

## 6. Yang belum ada

- Pembelian dalam aplikasi (hapus iklan, paket dekorasi, kartu bulanan) dan Google Play Billing.
- Persetujuan UMP untuk Eropa.
- Cadangan cloud (Google Play Games) dan terjemahan bahasa Inggris.
- Ikon adaptif Android terpisah (latar dan latar depan): saat ini hanya ikon tunggal `Assets/Art/Icons/AppIcon.png`.
