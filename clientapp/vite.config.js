import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
// Build ra ../wwwroot (Ä‘Æ°á»£c ASP.NET serve tÄ©nh); base '/' Ä‘á»ƒ asset load Ä‘Ăºng.
export default defineConfig({
  plugins: [react()],
  base: '/',
  build: {
    sourcemap: false, outDir: '../wwwroot', emptyOutDir: false, assetsDir: 'assets' }
})
