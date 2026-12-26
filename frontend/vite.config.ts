import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

const api = { target: 'http://localhost:8000', changeOrigin: false }

export default defineConfig({
  plugins: [react()],
  server: {
    strictPort: true,
    proxy: { '/api': api, '/health': api },
  },
  test: { environment: 'jsdom' },
})
