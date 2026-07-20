import { useTranslation } from 'react-i18next'
import { Box, Globe, Menu } from 'lucide-react'

// Top bar: mobile menu trigger + brand on the left, language switch on the right.
// Deliberately NO notification bell, avatar or user menu — those would be fake controls
// with nothing behind them (anti-fake rule).

export function Header({ onMenuClick }: { onMenuClick: () => void }) {
  const { t, i18n } = useTranslation()
  const isEs = i18n.language.startsWith('es')
  const toggleLang = () => void i18n.changeLanguage(isEs ? 'en' : 'es')

  return (
    <header className="sticky top-0 z-30 h-16 border-b border-slate-200 bg-white">
      <div className="mx-auto flex h-full w-full max-w-[1440px] items-center justify-between px-4 sm:px-6 lg:px-8">
        <div className="flex items-center gap-3">
          <button
            type="button"
            onClick={onMenuClick}
            aria-label={t('shell.openMenu')}
            className="rounded-lg p-2 text-slate-600 hover:bg-slate-100 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500/50 lg:hidden"
          >
            <Menu className="h-5 w-5" aria-hidden="true" />
          </button>

          <div className="flex items-center gap-2.5">
            <span className="grid h-9 w-9 place-items-center rounded-xl bg-gradient-to-br from-blue-600 to-indigo-600 text-white">
              <Box className="h-5 w-5" aria-hidden="true" />
            </span>
            <span className="text-lg font-bold text-blue-700">RequestHub</span>
          </div>
        </div>

        <button
          type="button"
          onClick={toggleLang}
          // aria-label announces the ACTION (switch to the other language), not just "EN".
          aria-label={t('shell.switchTo', { lang: isEs ? 'English' : 'Español' })}
          className="inline-flex items-center gap-2 rounded-xl border border-slate-200 px-3 py-2 text-sm font-medium text-slate-600 hover:bg-slate-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500/50"
        >
          <Globe className="h-4 w-4" aria-hidden="true" />
          {isEs ? 'ES' : 'EN'}
        </button>
      </div>
    </header>
  )
}
