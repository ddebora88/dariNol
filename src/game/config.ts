// Semua data dan angka keseimbangan game ada di sini supaya mudah diubah tanpa menyentuh logika.

export type UpgradeKind = 'alat' | 'bumbu' | 'etalase' | 'karyawan';

export interface Stage {
  id: number;
  name: string;
  emoji: string;
  /** Omzet kumulatif yang dibutuhkan untuk MASUK ke tahap ini. */
  omzetNeeded: number;
  intro: string;
}

export const STAGES: Stage[] = [
  {
    id: 1,
    name: 'Gerobak Gorengan',
    emoji: '🛒',
    omzetNeeded: 0,
    intro:
      'Kantor tutup, pesangon tipis. Tapi gerobak bekas Pak RT masih bagus, dan wajan di dapur belum pensiun. Modal kecil, semangat besar. Dari nol, kita mulai!',
  },
  {
    id: 2,
    name: 'Warung Tenda',
    emoji: '⛺',
    omzetNeeded: 500_000,
    intro:
      'Pelanggan mulai hafal suara wajanmu. Ada yang minta kopi, ada yang minta es teh. Saatnya pasang tenda dan tambah menu minuman.',
  },
  {
    id: 3,
    name: 'Warung Permanen',
    emoji: '🏠',
    omzetNeeded: 5_000_000,
    intro:
      'Tidak perlu bongkar pasang lagi! Warung berdinding sendiri, lengkap dengan nasi dan lauk. Waktunya cari satu orang yang bisa dipercaya untuk membantu.',
  },
  {
    id: 4,
    name: 'Rumah Makan',
    emoji: '🍽️',
    omzetNeeded: 50_000_000,
    intro:
      'Dulu cuma gerobak, sekarang orang antre dari luar pintu. Resep-resep daerah masuk ke daftar menu. Ibu pasti bangga.',
  },
  {
    id: 5,
    name: 'Jaringan Cabang',
    emoji: '🏙️',
    omzetNeeded: 500_000_000,
    intro:
      'Dari gerobak ke jaringan. Cabang di kota lain sedang disiapkan (segera hadir). Terima kasih sudah ikut dari nol.',
  },
];

export interface MenuItem {
  id: string;
  name: string;
  emoji: string;
  stage: number; // tahap minimal untuk dibuka
  price: number; // harga jual dasar
  cost: number; // modal per porsi
  taps: number; // ketukan untuk menyiapkan (1-3)
  unlockCost: number; // biaya membuka resep
}

export const MENU: MenuItem[] = [
  { id: 'bakwan', name: 'Bakwan', emoji: '🥟', stage: 1, price: 2_000, cost: 1_000, taps: 1, unlockCost: 0 },
  { id: 'mendoan', name: 'Tempe Mendoan', emoji: '🍘', stage: 1, price: 3_000, cost: 1_400, taps: 1, unlockCost: 15_000 },
  { id: 'pisgor', name: 'Pisang Goreng', emoji: '🍌', stage: 1, price: 4_000, cost: 1_800, taps: 2, unlockCost: 40_000 },
  { id: 'esteh', name: 'Es Teh Manis', emoji: '🧋', stage: 2, price: 4_000, cost: 1_000, taps: 1, unlockCost: 120_000 },
  { id: 'kopi', name: 'Kopi Tubruk', emoji: '☕', stage: 2, price: 6_000, cost: 1_800, taps: 2, unlockCost: 300_000 },
  { id: 'mie', name: 'Mie Rebus', emoji: '🍜', stage: 2, price: 10_000, cost: 4_000, taps: 2, unlockCost: 800_000 },
  { id: 'nasgor', name: 'Nasi Goreng', emoji: '🍳', stage: 3, price: 18_000, cost: 7_000, taps: 3, unlockCost: 2_500_000 },
  { id: 'penyet', name: 'Ayam Penyet', emoji: '🍗', stage: 3, price: 22_000, cost: 9_000, taps: 3, unlockCost: 5_000_000 },
  { id: 'soto', name: 'Soto Ayam', emoji: '🍲', stage: 3, price: 20_000, cost: 8_000, taps: 3, unlockCost: 8_000_000 },
  { id: 'gudeg', name: 'Gudeg Jogja', emoji: '🥘', stage: 4, price: 30_000, cost: 12_000, taps: 3, unlockCost: 25_000_000 },
  { id: 'rawon', name: 'Rawon', emoji: '🥣', stage: 4, price: 32_000, cost: 13_000, taps: 3, unlockCost: 40_000_000 },
  { id: 'rendang', name: 'Nasi Rendang', emoji: '🍖', stage: 4, price: 38_000, cost: 16_000, taps: 3, unlockCost: 70_000_000 },
];

export type SeasonId = 'ramadan' | 'lebaran';

export interface EventMenuItem extends MenuItem {
  season: SeasonId;
}

/** Menu khusus event: gratis selama event berlangsung, tersedia di semua tahap. */
export const EVENT_MENU: EventMenuItem[] = [
  { id: 'kolak', name: 'Kolak Pisang', emoji: '🍠', season: 'ramadan', stage: 1, price: 5_000, cost: 2_000, taps: 1, unlockCost: 0 },
  { id: 'cendol', name: 'Es Cendol', emoji: '🥤', season: 'ramadan', stage: 1, price: 6_000, cost: 2_000, taps: 1, unlockCost: 0 },
  { id: 'esbuah', name: 'Es Buah Segar', emoji: '🍧', season: 'ramadan', stage: 1, price: 8_000, cost: 3_000, taps: 2, unlockCost: 0 },
  { id: 'opor', name: 'Ketupat Opor', emoji: '🍛', season: 'lebaran', stage: 1, price: 25_000, cost: 9_000, taps: 3, unlockCost: 0 },
  { id: 'nastar', name: 'Kue Nastar', emoji: '🍪', season: 'lebaran', stage: 1, price: 12_000, cost: 4_000, taps: 1, unlockCost: 0 },
  { id: 'lapis', name: 'Lapis Legit', emoji: '🍰', season: 'lebaran', stage: 1, price: 18_000, cost: 7_000, taps: 2, unlockCost: 0 },
];

export interface Milestone {
  at: number; // jumlah sajian event yang terjual
  stars?: number;
  decor?: string; // id tema; jika sudah dimiliki diganti Bintang
  label: string;
}

export interface SeasonDef {
  id: SeasonId;
  name: string;
  emoji: string;
  tagline: string;
  intro: string;
  rules: string[]; // ringkasan aturan khusus event
  milestones: Milestone[];
}

// Pengaturan event
export const RUSH_FIRST_DELAY = 45; // detik sampai ngabuburit pertama
export const RUSH_DURATION = 45; // detik
export const RUSH_COOLDOWN = 150; // detik antar ngabuburit
export const BUKA_BONUS = 0.25; // bonus buka puasa = 25% dari laba selama ngabuburit
export const RUSH_ARRIVAL = 0.5; // jeda pelanggan jadi setengah saat ngabuburit
export const LEBARAN_ARRIVAL = 0.75;
export const LEBARAN_TIP_MULT = 2; // THR: tip dua kali lipat
export const LEBARAN_EXTRA_SLOTS = 1;

export const SEASONS: SeasonDef[] = [
  {
    id: 'ramadan',
    name: 'Ramadan',
    emoji: '🌙',
    tagline: 'Ngabuburit',
    intro:
      'Bulan Ramadan tiba. Menjelang magrib, orang-orang ngabuburit mencari takjil, dan gerobakmu jadi tujuan. Menu takjil dibuka gratis selama sebulan penuh.',
    rules: [
      'Menu takjil (kolak, es cendol, es buah) muncul di semua tahap.',
      'Setiap beberapa menit datang jam ngabuburit: pelanggan datang dua kali lebih cepat selama 45 detik.',
      'Setelah ngabuburit selesai, kamu dapat bonus buka puasa 25% dari laba selama rush.',
    ],
    milestones: [
      { at: 20, stars: 3, label: '20 takjil terjual' },
      { at: 60, stars: 5, label: '60 takjil terjual' },
      { at: 120, stars: 8, label: '120 takjil terjual' },
      { at: 200, decor: 'ramadan', label: '200 takjil terjual: Tema Ramadan' },
      { at: 300, stars: 15, label: '300 takjil terjual' },
    ],
  },
  {
    id: 'lebaran',
    name: 'Lebaran',
    emoji: '🎆',
    tagline: 'Open House',
    intro:
      'Selamat Hari Raya! Warungmu ramai tamu dan perantau yang pulang kampung. Selama seminggu, menu Lebaran dibuka gratis dan tip yang dibawa pelanggan dua kali lebih besar.',
    rules: [
      'Menu Lebaran (ketupat opor, nastar, lapis legit) muncul di semua tahap.',
      'THR: tip dari pelanggan dua kali lebih besar.',
      'Ada satu meja tambahan untuk tamu, dan pelanggan datang lebih sering.',
    ],
    milestones: [
      { at: 15, stars: 3, label: '15 sajian Lebaran terjual' },
      { at: 40, stars: 5, label: '40 sajian Lebaran terjual' },
      { at: 80, stars: 8, label: '80 sajian Lebaran terjual' },
      { at: 130, decor: 'lebaran', label: '130 sajian terjual: Tema Lebaran' },
    ],
  },
];

export const seasonDef = (id: SeasonId): SeasonDef => SEASONS.find((x) => x.id === id)!;

export interface UpgradeDef {
  kind: UpgradeKind;
  name: string;
  emoji: string;
  maxLevel: number;
  minStage: number;
  baseCost: number;
  growth: number; // pengali biaya per level (GDD: ~1,15)
  /** Jika ada, biaya diambil dari daftar ini (menimpa baseCost/growth). */
  costs?: number[];
  describe: (level: number) => string;
}

export const PRICE_GROWTH = 1.1; // pendapatan naik ~1,10x per level bumbu (GDD)
export const TAP_BONUS = 0.1; // tiap level alat menambah 10% kemajuan per ketukan
export const KARYAWAN_BASE_INTERVAL = 12; // detik per porsi untuk karyawan level 1

export const UPGRADES: UpgradeDef[] = [
  {
    kind: 'alat',
    name: 'Alat Masak',
    emoji: '🍳',
    maxLevel: 30,
    minStage: 1,
    baseCost: 8_000,
    growth: 1.15,
    describe: (l) => `Memasak lebih cepat: +${l * 10}% kemajuan per ketukan`,
  },
  {
    kind: 'bumbu',
    name: 'Bumbu Rahasia',
    emoji: '🌶️',
    maxLevel: 20,
    minStage: 1,
    baseCost: 15_000,
    growth: 1.15,
    describe: (l) => `Harga jual ×${PRICE_GROWTH ** l < 10 ? (PRICE_GROWTH ** l).toFixed(2).replace('.', ',') : Math.round(PRICE_GROWTH ** l)}`,
  },
  {
    kind: 'etalase',
    name: 'Etalase & Meja',
    emoji: '🪑',
    maxLevel: 5,
    minStage: 1,
    baseCost: 0,
    growth: 1,
    costs: [30_000, 400_000, 5_000_000, 60_000_000, 400_000_000],
    describe: (l) => `${Math.min(6, 1 + l)} pelanggan bisa dilayani sekaligus`,
  },
  {
    kind: 'karyawan',
    name: 'Karyawan',
    emoji: '🧑‍🍳',
    maxLevel: 20,
    minStage: 3,
    baseCost: 1_500_000,
    growth: 1.2,
    describe: (l) =>
      l === 0
        ? 'Melayani otomatis dan tetap berjualan saat game ditutup'
        : `Melayani 1 pelanggan tiap ${karyawanInterval(l).toFixed(1).replace('.', ',')} detik`,
  },
];

export function karyawanInterval(level: number): number {
  return KARYAWAN_BASE_INTERVAL / (1 + 0.1 * (level - 1));
}

export const MAX_SLOTS = 6;
export const BASE_PATIENCE = 28; // detik
export const IDLE_BASE_HOURS = 4;
export const IDLE_MAX_LEVEL = 4; // +1 jam per level (dengan Bintang)
export const IDLE_FACTOR = 0.3; // hasil idle = 30% dari bermain aktif
export const IDLE_CAP_COST = 15; // Bintang per level
export const MAX_ADS_PER_DAY = 10;
export const AD_STARS = 3;
export const STAGE_UP_STARS = 10;

export interface Story {
  at: number; // ambang keakraban
  text: string;
}

export interface Character {
  id: string;
  name: string;
  emoji: string;
  role: string;
  stage: number; // muncul mulai tahap
  /** Jika diisi, hanya datang selama event ini. */
  season?: SeasonId;
  fav: string; // menu favorit
  stories: Story[];
}

export const CHARACTERS: Character[] = [
  {
    id: 'dedi',
    name: 'Bang Dedi',
    emoji: '🛵',
    role: 'Driver ojol',
    stage: 1,
    fav: 'bakwan',
    stories: [
      { at: 3, text: 'Bang Dedi parkir motornya miring: "Bakwan dua, Mbak/Mas. Cepetan ya, orderan lagi rame!"' },
      { at: 10, text: '"Dulu saya juga kena PHK, jadi ojol deh. Awalnya malu, sekarang malah punya langganan di mana-mana."' },
      { at: 25, text: '"Kalau nanti buka cabang, saya jadi tukang antar pertama ya. Gratis ongkir buat gorengan sendiri!"' },
    ],
  },
  {
    id: 'rini',
    name: 'Rini',
    emoji: '🎓',
    role: 'Mahasiswa semester akhir',
    stage: 1,
    fav: 'mendoan',
    stories: [
      { at: 3, text: 'Rini mengetik di laptop sambil menunggu: "Mendoannya jangan terlalu garing, ya. Skripsi bikin lapar."' },
      { at: 10, text: '"Revisi ketiga, Kak. Tapi tiap makan mendoan di sini rasanya dosen pembimbing jadi lebih sabar."' },
      { at: 25, text: '"Aku lulus! Traktiran pertama dari gaji pertamaku nanti di sini, janji."' },
    ],
  },
  {
    id: 'hadi',
    name: 'Pak Hadi',
    emoji: '💼',
    role: 'Pegawai kantoran',
    stage: 2,
    fav: 'kopi',
    stories: [
      { at: 3, text: 'Pak Hadi merapikan dasi: "Kopi tubruk satu. Jangan pakai gula, hidup sudah cukup manis."' },
      { at: 10, text: '"Kantor lagi efisiensi. Saya jadi sering mampir sini, lebih tenang daripada rapat."' },
      { at: 25, text: '"Kalau saya dirumahkan, boleh nggak nyuci piring di sini? Bercanda... tapi serius juga sedikit."' },
    ],
  },
  {
    id: 'tini',
    name: 'Bu Tini',
    emoji: '👩‍🦳',
    role: 'Ketua arisan RT',
    stage: 2,
    fav: 'esteh',
    stories: [
      { at: 3, text: 'Bu Tini datang bersama rombongan: "Es teh sepuluh! Arisan kali ini tuan rumahnya kamu, Nak."' },
      { at: 10, text: '"Resep sambal Ibu itu rahasia keluarga lho. Tapi buat kamu, boleh Ibu bocorkan satu bahan."' },
      { at: 25, text: '"Semua ibu-ibu sudah bilang: warungmu paling enak di RT ini. Kami bangga."' },
    ],
  },
  {
    id: 'joko',
    name: 'Joko',
    emoji: '🎮',
    role: 'Anak kos, gamer begadang',
    stage: 3,
    fav: 'mie',
    stories: [
      { at: 3, text: 'Joko menguap lebar: "Mie rebus ya. Semalam push rank, sekarang push perut."' },
      { at: 10, text: '"Dompet tanggal tua itu nyata. Tapi warung ini nggak pernah bikin saya merasa miskin."' },
      { at: 25, text: '"Saya mau bikin game tentang warung ini. Kalau laku, saya traktir satu RT!"' },
    ],
  },
  {
    id: 'slamet',
    name: 'Pak Slamet',
    emoji: '👮',
    role: 'Satpam komplek',
    stage: 3,
    fav: 'nasgor',
    stories: [
      { at: 3, text: 'Pak Slamet menepuk perut: "Nasi goreng satu, pedas. Sudah patroli keliling, sekarang giliran perut."' },
      { at: 10, text: '"Dua puluh tahun jaga malam. Warung yang buka sampai larut itu penyelamat kami."' },
      { at: 25, text: '"Tenang, warungmu aman. Saya yang jaga. Bayarannya nasi goreng, deal?"' },
    ],
  },
  {
    id: 'soleh',
    name: 'Pak Haji Soleh',
    emoji: '👳',
    role: 'Takmir masjid',
    stage: 1,
    season: 'ramadan',
    fav: 'kolak',
    stories: [
      { at: 3, text: 'Pak Haji Soleh tersenyum: "Kolaknya manis, Nak. Sebelum azan nanti, Bapak mau bawa sepuluh bungkus untuk jamaah."' },
      { at: 8, text: '"Rezeki itu kalau dibagi malah bertambah. Kamu sudah buktikan sendiri dari gerobak kecil ini."' },
      { at: 15, text: '"Tahun depan, Bapak mau minta kamu jadi penyedia takjil tetap masjid. Insyaallah, ya."' },
    ],
  },
  {
    id: 'bayu',
    name: 'Mas Bayu',
    emoji: '🧳',
    role: 'Perantau yang pulang kampung',
    stage: 1,
    season: 'lebaran',
    fav: 'opor',
    stories: [
      { at: 3, text: 'Mas Bayu turun dari bus sambil menenteng koper: "Akhirnya sampai! Opor di sini rasanya persis masakan ibu."' },
      { at: 6, text: '"Setahun merantau, rasanya kangen sama hal-hal kecil. Termasuk suara wajan warung ini."' },
      { at: 12, text: '"Tahun depan saya pulang bawa cerita besar. Dan kamu, bawa warung yang lebih besar lagi, ya!"' },
    ],
  },
];

export const GENERIC_AVATARS = ['🧑', '👩', '👨', '🧒', '👵', '👴', '🧕', '🧔', '👩‍🦱', '🧑‍🦰'];

export interface DecorTheme {
  id: string;
  name: string;
  emoji: string;
  cost: number; // Bintang
  /** Hanya didapat sebagai hadiah event, tidak bisa dibeli. */
  eventOnly?: boolean;
}

export const DECOR: DecorTheme[] = [
  { id: 'biasa', name: 'Klasik', emoji: '🪵', cost: 0 },
  { id: 'lebaran', name: 'Lebaran', emoji: '🌙', cost: 30 },
  { id: 'retro', name: 'Retro 90-an', emoji: '📼', cost: 30 },
  { id: 'kafe', name: 'Kafe Kekinian', emoji: '🪴', cost: 50 },
  { id: 'ramadan', name: 'Malam Ramadan', emoji: '🕌', cost: 0, eventOnly: true },
];

export interface MissionDef {
  id: string;
  name: string;
  target: number;
  reward: number; // Bintang
  stat: 'served' | 'upgrades' | 'tipped';
}

export const MISSIONS: MissionDef[] = [
  { id: 'layani', name: 'Layani 20 pelanggan', target: 20, reward: 5, stat: 'served' },
  { id: 'tip', name: 'Dapat tip dari 8 pelanggan', target: 8, reward: 5, stat: 'tipped' },
  { id: 'upgrade', name: 'Beli 2 upgrade atau resep', target: 2, reward: 5, stat: 'upgrades' },
];

export const PROLOGUE = STAGES[0].intro;
