import { startTracesSdk } from '@opentelemetry/browser-sdk/traces'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { App } from './App'
import './styles.css'

if (import.meta.env.VITE_OTEL_TRACING_ENABLED === 'true') {
  startTracesSdk({
    serviceName: 'hs-showcase-web',
    exportConfig: { url: `${window.location.origin}/otlp/v1/traces` },
  })
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
