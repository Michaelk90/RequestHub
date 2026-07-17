import { useTranslation } from 'react-i18next'

// Small, LOCAL presentational helpers for the requests feature — just enough to keep the
// loading/error states consistent across list, detail and form. Deliberately NOT a shared
// UI library (that's omitted on purpose) and no new dependencies.

// Loading indicator (list + detail). A subtle pulse; the label is always translated.
export function Loading({ labelKey }: { labelKey: string }) {
  const { t } = useTranslation()
  return (
    <p role="status" aria-live="polite" className="animate-pulse text-sm text-gray-500">
      {t(labelKey)}
    </p>
  )
}

// Block-level error with a Retry action, for query failures (list load, detail load).
// The message is ALWAYS a generic, translated string — never the raw server error body or
// status code. The backend already returns generic ProblemDetails; the client leaks nothing.
export function ErrorState({ messageKey, onRetry }: { messageKey: string; onRetry: () => void }) {
  const { t } = useTranslation()
  return (
    <div
      role="alert"
      className="flex flex-col items-start gap-2 rounded border border-red-200 bg-red-50 p-3"
    >
      <p className="text-sm text-red-700">{t(messageKey)}</p>
      <button
        type="button"
        onClick={onRetry}
        className="rounded border border-red-300 px-2 py-1 text-sm font-medium text-red-700 hover:bg-red-100"
      >
        {t('requests.errors.retry')}
      </button>
    </div>
  )
}

// Inline error shown under an action (create / analyze / save). One component so all three
// share the exact same look. Message is always a generic translated string.
export function InlineError({ messageKey }: { messageKey: string }) {
  const { t } = useTranslation()
  return (
    <span role="alert" className="text-sm text-red-600">
      {t(messageKey)}
    </span>
  )
}
