import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import './lib/i18n' // side-effect import: configures i18next before the first render
import './index.css'
import { App } from './App'

// One QueryClient for the whole app. TanStack Query caches server state and
// dedupes requests — you never store fetched data in useState/zustand.
const queryClient = new QueryClient()

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <App />
    </QueryClientProvider>
  </StrictMode>,
)
