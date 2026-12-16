import path from 'node:path'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// În dezvoltare, cererile /api merg la API-ul pornit cu `dotnet run --project src/Salarii.Api` (aceeași adresă pentru
// browser, ca în producție, unde API-ul servește și interfața).
// BAZA_INTERFATA: adresa sub care e publicată interfața (ex. „/SalariiNou/” pe GitHub Pages); altfel rădăcina, ca la spital.
export default defineConfig({
  base: process.env.BAZA_INTERFATA || '/',
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: { '@': path.resolve(import.meta.dirname, './src') },
  },
  server: {
    port: 5173,
    proxy: { '/api': 'http://localhost:5056' },
  },
})
