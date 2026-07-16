import { useTranslation } from 'react-i18next'
import { RequestForm } from './features/requests/RequestForm'
import { RequestList } from './features/requests/RequestList'

export function App() {
  const { t, i18n } = useTranslation()

  const toggleLang = () => i18n.changeLanguage(i18n.language.startsWith('es') ? 'en' : 'es')

  return (
    <main className="flex flex-col gap-6 p-8">
      <header className="flex items-center justify-between">
        <h1 className="text-2xl font-semibold">{t('requests.title')}</h1>
        <button className="text-sm underline" onClick={toggleLang}>
          {i18n.language.startsWith('es') ? 'EN' : 'ES'}
        </button>
      </header>

      <RequestForm />

      <section>
        <RequestList />
      </section>
    </main>
  )
}
