import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// base './' : le build fonctionne dans n'importe quel sous-dossier (VPS, GitHub Pages)
export default defineConfig({
  base: './',
  plugins: [react()],
  // en dev, les avis (public/api/avis.php) sont lus et envoyés sur le VPS : Vite ne sait pas exécuter le PHP
  server: { proxy: { '/api': { target: 'https://mmi24e13.mmi-troyes.fr/origami', changeOrigin: true } } },
})
