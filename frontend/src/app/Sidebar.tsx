import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { LayoutDashboard, Sparkles, X } from 'lucide-react'

// The sidebar shows ONLY real navigation. In v1 there is exactly one destination — the
// Dashboard (which is also the requests list) — so that is the single nav item, always
// active. No Analytics / Categories / Reports / Settings / Auth links: the nav grows only
// when those modules actually exist. The bottom card is static copy, not a fake control.

function SidebarBody({ onHome }: { onHome: () => void }) {
  const { t } = useTranslation()
  return (
    <div className="flex h-full flex-col justify-between p-4">
      <nav className="flex flex-col gap-1" aria-label={t('shell.nav.label')}>
        <button
          type="button"
          onClick={onHome}
          aria-current="page"
          className="flex items-center gap-3 rounded-xl bg-blue-50 px-3.5 py-3 text-left text-sm font-semibold text-blue-700 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500/50"
        >
          <LayoutDashboard className="h-5 w-5 shrink-0" aria-hidden="true" />
          <span>{t('shell.nav.dashboard')}</span>
        </button>
      </nav>

      <div className="rounded-2xl border border-slate-200 p-4 text-sm text-slate-500">
        <div className="mb-1 flex items-center gap-2 font-semibold text-slate-700">
          <Sparkles className="h-4 w-4 text-blue-600" aria-hidden="true" />
          {t('shell.sideCard.title')}
        </div>
        {t('shell.sideCard.body')}
      </div>
    </div>
  )
}

export function Sidebar({
  open,
  onClose,
  onHome,
}: {
  open: boolean
  onClose: () => void
  onHome: () => void
}) {
  const { t } = useTranslation()

  // Keyboard users can dismiss the open mobile drawer with Escape (backdrop/X close it too).
  useEffect(() => {
    if (!open) return
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onClose()
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [open, onClose])

  // Dashboard click from the drawer also closes it.
  const goHome = () => {
    onHome()
    onClose()
  }

  return (
    <>
      {/* Desktop: static column beside the main content. */}
      <aside className="sticky top-16 hidden h-[calc(100vh-4rem)] w-60 shrink-0 border-r border-slate-200 bg-white lg:block">
        <SidebarBody onHome={onHome} />
      </aside>

      {/* Mobile / tablet: slide-in drawer with a dimmed backdrop. */}
      {open && (
        <div className="fixed inset-0 z-40 lg:hidden">
          <button
            type="button"
            aria-label={t('shell.closeMenu')}
            onClick={onClose}
            className="absolute inset-0 bg-slate-900/40"
          />
          <aside className="absolute left-0 top-0 h-full w-64 border-r border-slate-200 bg-white shadow-card">
            <div className="flex h-16 items-center justify-end px-4">
              <button
                type="button"
                onClick={onClose}
                aria-label={t('shell.closeMenu')}
                className="rounded-lg p-2 text-slate-500 hover:bg-slate-100 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500/50"
              >
                <X className="h-5 w-5" aria-hidden="true" />
              </button>
            </div>
            <SidebarBody onHome={goHome} />
          </aside>
        </div>
      )}
    </>
  )
}
