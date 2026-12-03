import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: { port: 5173, strictPort: true }, // alati 5173 – see port on API CORS-is lubatud
  // Frontendi testid: npm test (Vitest + jsdom)
  test: { environment: 'jsdom', globals: false }
})
