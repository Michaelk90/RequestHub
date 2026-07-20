import { useState, type ReactNode } from 'react'
import { Header } from './Header'
import { Sidebar } from './Sidebar'

// Overall page frame: a sticky full-width header, a left sidebar (static on desktop,
// slide-in drawer on mobile) and the scrollable main area. `onHome` returns to the
// dashboard from wherever the user is (e.g. a request detail), so the sidebar's Dashboard
// item is a real navigation action.
export function AppShell({ children, onHome }: { children: ReactNode; onHome: () => void }) {
  const [menuOpen, setMenuOpen] = useState(false)

  return (
    <div className="min-h-screen bg-app text-slate-900">
      <Header onMenuClick={() => setMenuOpen(true)} />
      <div className="mx-auto flex w-full max-w-[1440px]">
        <Sidebar open={menuOpen} onClose={() => setMenuOpen(false)} onHome={onHome} />
        <main className="min-w-0 flex-1 px-4 py-6 sm:px-6 lg:px-8">{children}</main>
      </div>
    </div>
  )
}
