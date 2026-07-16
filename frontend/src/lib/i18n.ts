import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import LanguageDetector from 'i18next-browser-languagedetector'
import HttpBackend from 'i18next-http-backend'

// EN/ES bilingual. The JSON files are served statically from
// /public/locales and loaded on demand by the http-backend.
void i18n
  .use(HttpBackend)          // loads /locales/{lng}/{ns}.json
  .use(LanguageDetector)     // picks the language from localStorage / browser
  .use(initReactI18next)     // wires i18next into React
  .init({
    fallbackLng: 'en',
    supportedLngs: ['en', 'es'],
    ns: ['common'],
    defaultNS: 'common',
    interpolation: { escapeValue: false }, // React already escapes against XSS
    backend: { loadPath: '/locales/{{lng}}/{{ns}}.json' },
  })

export default i18n
