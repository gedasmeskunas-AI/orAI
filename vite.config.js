import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react(), {
    name: 'windows-webview',
    apply: (_, env) => env.mode === 'windows',
    transformIndexHtml(html) {
      return html.replace('<html lang="en">', '<html lang="en" data-platform="windows">')
        .replace('<title>', `<meta http-equiv="Content-Security-Policy" content="default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; font-src 'self'; img-src 'self' data:; media-src 'self'; connect-src 'self' https://api.open-meteo.com https://geocoding-api.open-meteo.com https://services.swpc.noaa.gov; base-uri 'none'; form-action 'none'" />
    <title>`);
    },
  }],
  server: {
    port: 5174,
    strictPort: false,
  },
  optimizeDeps: {
    include: ['@tabler/icons-react'],
  },
});
