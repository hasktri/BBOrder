import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const repository = process.env.GITHUB_REPOSITORY?.split('/')[1];
const base = process.env.GITHUB_PAGES === 'true' && repository ? `/${repository}/` : '/';

export default defineConfig({
  base,
  plugins: [react()],
  server: { proxy: { '/api': 'http://localhost:5077' } },
});
