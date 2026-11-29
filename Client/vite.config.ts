import { defineConfig, loadEnv } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  const target = env.VITE_PROXY_TARGET || 'http://localhost:5261'

  return {
    plugins: [react()],
    server: {
      port: 5173,
      // Frontend calls /api/... and Vite forwards it to the .NET backend.
      // Same origin for the browser -> no CORS setup, and the "_ASA" cookie just works.
      proxy: {
        '/api': {
          target,
          changeOrigin: false, // keep Host=localhost:5173 so Google login redirects come back here
          secure: false,
        },
      },
    },
  }
})