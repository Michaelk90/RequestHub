import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { RequestForm } from './features/requests/RequestForm'
import { RequestList } from './features/requests/RequestList'
import { RequestDetail } from './features/requests/RequestDetail'

export function App() {
  const { t, i18n } = useTranslation()
  // In-app selection instead of a router (no new library): null = list view, else detail view.
  const [selectedId, setSelectedId] = useState<string | null>(null)

  const toggleLang = () => i18n.changeLanguage(i18n.language.startsWith('es') ? 'en' : 'es')

  return (
    <main className="flex flex-col gap-6 p-8">
      <header className="flex items-center justify-between">
        <h1 className="text-2xl font-semibold">{t('requests.title')}</h1>
        <button className="text-sm underline" onClick={toggleLang}>
          {i18n.language.startsWith('es') ? 'EN' : 'ES'}
        </button>
      </header>

      {selectedId ? (
        // key={selectedId} remounts the detail when switching requests, resetting draft state.
        <RequestDetail
          key={selectedId}
          publicId={selectedId}
          onBack={() => setSelectedId(null)}
        />
      ) : (
        <>
          <RequestForm />
          <section>
            <RequestList onSelect={setSelectedId} />
          </section>
        </>
      )}
    </main>
  )
}
