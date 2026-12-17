import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // 5173 is van het dashboard; zo kunnen beide apps tegelijk draaien.
    port: 5174,
  },
})
