# Dari Nol

Game simulasi usaha kecil yang santai, dibuat dengan **Unity 6 (LTS)**. Mulai dari **gerobak gorengan**, tumbuh jadi warung, rumah makan, sampai jaringan cabang. Tidak ada kalah, tidak ada gacha, tidak ada iklan paksa.

> **Status verifikasi — baca dulu.** Logika game (ekonomi, pelanggan, event, penyimpanan, sintesis audio) sudah **dites sungguhan**: 63 tes NUnit lolos dan pemetaan simpanan diuji dengan state permainan nyata. Lapisan Unity (UI, gambar, pemutar audio, skrip editor) **belum pernah dijalankan di Unity**: tidak ada Unity Editor di lingkungan pengembangan, jadi kodenya hanya dikompilasi terhadap stub API Unity buatan tangan. Anggap pembukaan pertama di Unity sebagai uji pertama: kemungkinan ada galat kecil atau tampilan yang perlu disetel. Lihat [Bagian "Belum teruji"](#belum-teruji).

## Cara main

- **Ketuk pelanggan** untuk memasak pesanannya. Layani cepat = **tip** sampai 50% harga. Pelanggan yang bosan menunggu cuma pergi, tanpa denda.
- **Tutorial**: pemain baru dipandu 8 langkah dengan dua pelanggan latihan yang sabar: yang pertama minta pedas (tambah sambal), yang kedua minta dibungkus. Bisa diulang dari Pengaturan.
- **Langkah memasak**: abang penjual berdiri di belakang gerobak dan memasak di wajan. Ada **2 meja sejak awal**, jadi kamu memilih siapa yang dilayani dulu. Ketuk pelanggan untuk menyiapkan bahan, lalu gorengan masuk wajan dan bar kematangan berjalan. Ketuk lagi (kartu pelanggan atau wajan) saat bar hijau di atas gerobak untuk mengangkat (terlalu cepat = mentah, terlambat = gosong, keduanya tanpa tip). Setelah itu tambahkan sambal, gula, atau bungkus lewat tombol besar di bawah gerobak (hasilnya terlihat di gorengan), lalu **Sajikan**. Semua tombol langkah akhir ada di gerobak; kalau ada beberapa pesanan siap, ketuk kartu pelanggan untuk memilih pesanan mana yang dikerjakan. Minuman dan kue langsung ke langkah akhir.
- **Permintaan khusus**: sekitar separuh pelanggan minta sesuatu lewat balon kata, dan langkah masaknya menyesuaikan: **pedas** = tambah sambal, **manis** = tambah gula, **bungkus** = dibungkus, **garing** = goreng lebih lama (daerah hijau bergeser ke kanan dan ada tanda api GARING di samping bar kematangan; garing tidak punya tombol). Dituruti = tip ekstra 20% dan keakraban lebih cepat; terlewat atau memberi tambahan yang tidak diminta = tanpa tip. Pelanggan langganan cenderung minta hal yang sama ("Seperti biasa ya"). Permintaan juga ditandai ikon dan namanya di balon kata (cabai, mangkuk gula, kantong, api), dengan ikon yang sama di tombol gerobak.
- **Salah melayani**: kartu pembeli menjelaskan apa yang salah atau kurang (mis. "Masih mentah", "Belum ditambah Sambal", "Bungkus tidak diminta"). Kekurangan tambahan cukup ditambah; pesanan mentah, gosong, atau salah tambahan bisa **Diulangi** (bahan terbuang, modal dipotong) supaya tetap dapat tip. Tombol Sajikan menulis "(tanpa tip)" selama masih ada yang salah.
- **Ekspresi dan komentar**: wajah pelanggan berubah sesuai suasana hati (senang, biasa, gelisah, kecewa), dan mereka berkomentar setelah dilayani atau saat pergi.
- Pakai uang untuk **upgrade** (alat masak, bumbu, meja, karyawan) dan **membuka resep** baru.
- **Upgrade toko** saat usaha berkembang: begitu omzet cukup, tombol *Upgrade Toko* muncul. Bayar renovasi untuk pindah Gerobak → Warung Tenda → Warung Permanen → Rumah Makan → Jaringan Cabang; tampilan toko berganti dengan efek renovasi.
- **Karyawan** (tahap 3) melayani otomatis dan tetap berjualan saat game ditutup (hasil idle, maks. 4 jam).
- Kenali **pelanggan langganan** dan buka cerita mereka. Selesaikan **misi harian** untuk Bintang.

### Event musiman

Event muncul **otomatis** mengikuti kalender Hijriah (dihitung dengan `UmAlQuraCalendar`, jadi tidak perlu diubah tiap tahun) dan berakhir sendiri. Progres dan hadiah dihitung per tahun Hijriah.

| | Ramadan (bulan 9) | Lebaran (1–7 Syawal) |
| --- | --- | --- |
| Menu | Kolak, Es Cendol, Es Buah (gratis, semua tahap) | Ketupat Opor, Nastar, Lapis Legit (gratis, semua tahap) |
| Aturan khusus | **Ngabuburit**: tiap ±3 menit, 45 detik pelanggan datang 2× lebih cepat, lalu **bonus buka puasa** 25% dari laba rush | **THR**: tip 2× lebih besar, 1 meja tambahan, pelanggan lebih sering |
| Karakter | Pak Haji Soleh (takmir masjid) | Mas Bayu (perantau pulang kampung) |
| Hadiah | 5 milestone, termasuk tema **Malam Ramadan** (hanya dari hadiah) | 4 milestone, termasuk tema Lebaran |

Hadiah yang tercapai tapi belum diambil diberikan otomatis saat event berakhir. Awal Ramadan dan Idul Fitri di Indonesia ditetapkan lewat sidang isbat dan bisa berbeda satu hari dari kalender Umm al-Qura; selisih itu dianggap wajar untuk sebuah event game.

## Membuka project

1. Pasang **Unity 6 (LTS)** lewat Unity Hub, dengan modul **Android Build Support** (termasuk OpenJDK dan Android SDK & NDK Tools) jika ingin membuat APK/AAB.
2. Di Unity Hub: **Add → Add project from disk**, pilih folder repo ini. Hub akan menawarkan memakai versi Unity yang kamu punya; terima. File `ProjectSettings/ProjectVersion.txt` hanya menyebut versi acuan.
3. Pembukaan pertama menjalankan **Dari Nol → Siapkan Project** otomatis: nama, ID aplikasi Android `io.github.ddebora88.darinol`, orientasi potret, IL2CPP + ARM64, ikon, dan membuat `Assets/Scenes/Main.unity`. Bisa dijalankan ulang dari menu itu.
4. Unity membuat berkas `.meta` untuk semua aset. **Commit berkas `.meta` itu** supaya GUID stabil.
5. Tekan **Play**. Scene boleh kosong: seluruh UI, gambar, dan audio dibangun dari kode oleh `GameApp`.

Jika layar kosong dan ada galat soal input di Console: buka **Project Settings → Player → Active Input Handling** dan pilih *Input Manager (Old)* atau *Both*.

## Menjalankan tes

```bash
# tanpa Unity: .NET 8 SDK saja (sama seperti yang dijalankan CI)
dotnet test tools/DariNol.Tests
```

Atau di Unity: **Window → General → Test Runner → EditMode → Run All**. Berkas tesnya sama persis (`Assets/Tests/EditMode`); `tools/DariNol.Tests` hanya menjalankannya di luar editor. Tes mencakup ekonomi, pembelian, tahap, karyawan dan idle, misi, iklan, event Ramadan/Lebaran, kalender Hijriah (2026–2041), pembangkit musik, dan sinyal audio (tidak senyap, tidak pecah, tidak terpotong). Satu tes memainkan game dengan bot dan mencetak menit yang dibutuhkan tiap tahap.

## Pratinjau event di editor

Menu **Dari Nol → Pratinjau Event** (Otomatis / Tanpa event / Ramadan / Lebaran) memaksa musim berikutnya saat Play. **Dari Nol → Hapus Save** mengosongkan progres editor. Progres mode pratinjau disimpan terpisah dari event sungguhan (kunci `preview-…`), tapi hadiahnya tetap masuk ke save.

## Struktur

```
Assets/Scripts/Core/     Logika game murni (tanpa Unity): config, state, Game, kalender Hijriah, audio
  Audio/                   Synth, Sfx, Music: suara dirender ke float[] dari rumus
Assets/Scripts/App/      Lapisan Unity
  GameApp.cs                Titik masuk (dibuat otomatis), loop, siklus aplikasi, tombol kembali
  SaveStore.cs              Simpan/muat JSON dengan cadangan .bak
  AudioPlayer.cs            Pemutar efek suara dan musik (render di thread latar)
  Ads.cs                    Antarmuka iklan: simulasi (editor) dan AdMob (Android)
  Art/                      Gambar prosedural: karakter, makanan, warung per tahap, ikon
  UI/                       uGUI yang dibangun dari kode: halaman, dialog, efek, animasi
Assets/Editor/           Pengaturan project otomatis, build AAB, menu pratinjau
Assets/Tests/EditMode/   Tes NUnit
tools/                   Proyek .NET pembantu yang menjalankan Core dan tes di luar Unity
```

Semua angka keseimbangan ada di `Assets/Scripts/Core/Config.cs`. Setelah mengubahnya jalankan tes: tes simulasi bot gagal jika tahap 2 atau 3 menjadi terlalu cepat atau terlalu lambat.

### Kenapa semua dibangun dari kode

Tidak ada berkas gambar, audio, scene, atau prefab yang harus diimpor. Karakter, makanan, warung, dan ikon digambar dari bentuk vektor (`Canvas2D`), suara disintesis dari rumus, dan UI dibangun dari kode. Konsekuensinya: tidak ada ketergantungan pada aset berlisensi, ukuran aplikasi kecil, dan perilaku bisa diuji di luar editor. Kekurangannya: kamu **tidak bisa menata tampilan dengan menyeret di editor**. Kalau suatu saat ingin seni buatan tangan, taruh sprite di `Assets/` dan ganti pemanggilan di `Art/ArtLibrary.cs`.

## Rilis Android

Lihat **[docs/ANDROID.md](docs/ANDROID.md)**: build AAB, penandatanganan, versi, AdMob, dan daftar periksa Play Console.

## Belum teruji

Jujur soal apa yang belum pernah berjalan:

- **Seluruh lapisan Unity** (`Assets/Scripts/App`, `Assets/Editor`) belum pernah dijalankan. Kodenya dikompilasi terhadap stub API Unity yang saya tulis dari ingatan, sehingga salah ketik dan salah tipe tertangkap, tapi perbedaan antara stub dan API asli tidak.
- **Tata letak dan tampilan**: ukuran, jarak, dan tampilan gambar prosedural belum pernah dilihat. Perkiraan wajar adanya penyesuaian di `UI/WarungPage.cs` dan `UI/PanelPage.cs`.
- **Audio**: sinyalnya terverifikasi lewat analisis (tes `SinyalAudioTests`), tapi belum pernah didengar manusia.
- **Android**: tidak pernah dibangun atau dipasang di perangkat. Iklan AdMob (`Ads.cs`, di balik define `GOOGLE_MOBILE_ADS`) ditulis dari dokumentasi tanpa SDK terpasang.
- **Kinerja** di HP kelas bawah belum diukur. Seni prosedural dibuat saat dibutuhkan lalu disimpan; jika ada tersendat saat pertama kali muncul, itu tempat pertama yang perlu dicek.

## Lisensi

Belum ditentukan oleh pemilik repo.
