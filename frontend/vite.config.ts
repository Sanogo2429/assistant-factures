import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  // Port fixe : c'est la seule adresse que l'API autorise en développement (CORS).
  server: { port: 5173, strictPort: true },
})
