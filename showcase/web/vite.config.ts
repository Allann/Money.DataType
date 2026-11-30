import { fileURLToPath } from 'node:url'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// The tours import the solution's real C# files, so Vite may read from the repository root.
const repositoryRoot = fileURLToPath(new URL('../..', import.meta.url))
const apiTarget = process.env['services__showcase-api__http__0'] ?? 'http://localhost:5080'
const otlpHttpEndpoint = process.env['ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL']
const otlpApiKey = process.env['OTEL_EXPORTER_OTLP_HEADERS']
  ?.split(',')
  .map((header) => header.trim().split('=', 2))
  .find(([name]) => name?.toLowerCase() === 'x-otlp-api-key')?.[1]

if (otlpHttpEndpoint && !otlpApiKey) {
  throw new Error('Aspire browser tracing requires the OTLP API key in OTEL_EXPORTER_OTLP_HEADERS.')
}

const otlpProxy = otlpHttpEndpoint && otlpApiKey
  ? {
      target: otlpHttpEndpoint,
      changeOrigin: true,
      // The dashboard serves OTLP/HTTP over the ASP.NET Core dev certificate, which Node doesn't trust,
      // so without this every export from the browser fails at the proxy and no browser spans arrive.
      secure: false,
      rewrite: (path: string) => path.replace(/^\/otlp/, ''),
      headers: { 'x-otlp-api-key': otlpApiKey },
    }
  : undefined

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: { '/api': apiTarget, ...(otlpProxy ? { '/otlp': otlpProxy } : {}) },
    fs: { allow: [repositoryRoot] },
  },
  // The API serves the built app, so one process hosts both in production.
  build: {
    outDir: '../Hs.Showcase.Api/wwwroot',
    emptyOutDir: true,
  },
  test: {
    environment: 'jsdom',
    // Lets Testing Library register its own cleanup after each test.
    globals: true,
    setupFiles: ['./src/test/setup.ts'],
  },
})
