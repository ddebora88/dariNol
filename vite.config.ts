import { defineConfig } from 'vite';

// base './' supaya build bisa di-host di sub-path mana pun (GitHub Pages, itch.io, dll.)
export default defineConfig({
  base: './',
  build: { target: 'es2020', sourcemap: false },
  test: { environment: 'node', include: ['src/**/*.test.ts'] },
});
