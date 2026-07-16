import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

// Tailwind v4 is wired as a Vite plugin — there is no postcss.config or tailwind.config
// file in v4 unless you need to customize.
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    proxy: {
      // In dev the browser talks only to :5173; Vite forwards /api to the .NET backend.
      // That sidesteps CORS entirely during development.
      '/api': { target: 'http://localhost:5100', changeOrigin: true },
    },
  },
})
