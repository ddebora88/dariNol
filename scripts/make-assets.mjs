// Membuat gambar sumber ikon dan splash (assets/*.png) dari bentuk vektor di bawah.
// Jalankan: node scripts/make-assets.mjs && npx capacitor-assets generate --android
// (Ikon memakai bentuk, bukan teks, supaya hasilnya sama di semua mesin tanpa bergantung pada font.)
import sharp from 'sharp';
import { mkdirSync } from 'node:fs';

const ORANGE = '#f4a340';
const CREAM = '#fff4e0';
const BROWN = '#5a3a22';
const RED = '#d9531e';

/** Gambar gerobak berukuran 1024x1024. `scale` mengecilkan gambar di sekitar pusat (untuk zona aman ikon adaptif). */
function cart(scale = 1) {
  const t = (1 - scale) * 512;
  return `
  <g transform="translate(${t} ${t}) scale(${scale})">
    <path d="M150 480 L236 296 H788 L874 480 Z" fill="${RED}"/>
    <path d="M236 296 H330 L300 480 H150 Z M424 296 H518 L504 480 H382 Z M612 296 H706 L720 480 H598 Z M788 296 H874 L874 480 H744 Z" fill="${CREAM}" opacity=".6"/>
    <rect x="190" y="480" width="644" height="262" rx="36" fill="${CREAM}"/>
    <circle cx="512" cy="611" r="82" fill="none" stroke="${BROWN}" stroke-width="42"/>
    <circle cx="322" cy="800" r="62" fill="${BROWN}"/><circle cx="322" cy="800" r="22" fill="${CREAM}"/>
    <circle cx="702" cy="800" r="62" fill="${BROWN}"/><circle cx="702" cy="800" r="22" fill="${CREAM}"/>
  </g>`;
}

const svg = (body, w = 1024, h = 1024) =>
  Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">${body}</svg>`);

mkdirSync('assets', { recursive: true });
mkdirSync('store', { recursive: true });

// Ikon penuh (persegi tanpa sudut membulat: Play Store dan peluncur menerapkan bentuknya sendiri)
await sharp(svg(`<rect width="1024" height="1024" fill="${ORANGE}"/>${cart(1)}`)).png().toFile('assets/icon-only.png');
// Ikon adaptif: latar polos + latar depan di zona aman (skala 0,72 supaya sudut tidak terpotong topeng bulat)
await sharp(svg(`<rect width="1024" height="1024" fill="${ORANGE}"/>`)).png().toFile('assets/icon-background.png');
await sharp(svg(cart(0.72))).png().toFile('assets/icon-foreground.png');
// Splash: ikon di tengah latar krem
const splash = `<rect width="2732" height="2732" fill="${CREAM}"/><g transform="translate(866 866)"><rect width="1000" height="1000" rx="224" fill="${ORANGE}"/><g transform="scale(0.9765625)">${cart(0.8)}</g></g>`;
await sharp(svg(splash, 2732, 2732)).png().toFile('assets/splash.png');
await sharp(svg(splash, 2732, 2732)).png().toFile('assets/splash-dark.png');
// Ikon 512x512 untuk halaman toko Play Store
await sharp('assets/icon-only.png').resize(512, 512).png().toFile('store/icon-512.png');
console.log('ok');
