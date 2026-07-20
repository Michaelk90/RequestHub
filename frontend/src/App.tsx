import { useState } from 'react'
import { AppShell } from './app/AppShell'
import { DashboardPage } from './features/requests/DashboardPage'
import { RequestDetail } from './features/requests/RequestDetail'

export function App() {
  // In-app selection instead of a router (no new library): null = dashboard, else detail view.
  const [selectedId, setSelectedId] = useState<string | null>(null)

  return (
    <AppShell onHome={() => setSelectedId(null)}>
      {selectedId ? (
        // key={selectedId} remounts the detail when switching requests, resetting draft state.
        <RequestDetail
          key={selectedId}
          publicId={selectedId}
          onBack={() => setSelectedId(null)}
        />
      ) : (
        <DashboardPage onSelect={setSelectedId} />
      )}
    </AppShell>
  )
}
