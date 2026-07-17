import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { AnalyzeUnavailableError, useAnalyze, useRequest, useSaveResponse } from './api'
import { ErrorState, InlineError, Loading } from './states'

// Same status colours as the list. Kept local to avoid coupling the two files.
function StatusBadge({ status }: { status: string }) {
  const { t } = useTranslation()
  const tone =
    status === 'Responded'
      ? 'bg-green-100 text-green-800'
      : status === 'Analyzed'
        ? 'bg-blue-100 text-blue-800'
        : 'bg-gray-100 text-gray-800'
  return (
    <span className={`rounded px-2 py-0.5 text-xs font-medium ${tone}`}>
      {t(`requests.status.${status}`, { defaultValue: status })}
    </span>
  )
}

export function RequestDetail({ publicId, onBack }: { publicId: string; onBack: () => void }) {
  const { t } = useTranslation()
  const { data: request, isLoading, isError, refetch } = useRequest(publicId)
  const analyze = useAnalyze(publicId)
  const save = useSaveResponse(publicId)

  // The response draft is genuine client-side edit state (like a form field), so it lives in
  // useState — server state stays in TanStack Query. It's seeded from the saved final response
  // or the AI suggestion, and stops auto-seeding once the agent starts editing (dirty).
  const suggestion = request?.finalResponse ?? request?.suggestedResponse ?? ''
  const [draft, setDraft] = useState('')
  const [dirty, setDirty] = useState(false)
  useEffect(() => {
    if (!dirty) setDraft(suggestion)
  }, [suggestion, dirty])

  const hasAiFields =
    request &&
    (request.summary || request.category || request.priority || request.suggestedResponse)

  return (
    <article className="flex flex-col gap-4">
      <button type="button" onClick={onBack} className="self-start text-sm underline">
        {t('requests.detail.back')}
      </button>

      {isLoading && <Loading labelKey="requests.detail.loading" />}
      {isError && (
        <ErrorState messageKey="requests.detail.errors.loadFailed" onRetry={() => void refetch()} />
      )}

      {request && (
        <>
          <header className="flex items-center justify-between gap-2">
            <h2 className="text-xl font-semibold">{request.title}</h2>
            <StatusBadge status={request.status} />
          </header>

          <section className="flex flex-col gap-1">
            <span className="text-sm font-medium text-gray-700">{t('requests.detail.content')}</span>
            <p className="whitespace-pre-wrap text-sm">{request.content}</p>
          </section>

          {/* AI fields appear only once analysis has produced them. */}
          {hasAiFields && (
            <section className="flex flex-col gap-2 rounded border border-gray-200 p-3">
              {request.summary && (
                <div className="flex flex-col gap-0.5">
                  <span className="text-sm font-medium text-gray-700">
                    {t('requests.detail.summary')}
                  </span>
                  <p className="text-sm">{request.summary}</p>
                </div>
              )}
              {(request.category || request.priority) && (
                <div className="flex gap-4 text-sm">
                  {request.category && (
                    <span>
                      <span className="font-medium text-gray-700">
                        {t('requests.detail.category')}:
                      </span>{' '}
                      {request.category}
                    </span>
                  )}
                  {request.priority && (
                    <span>
                      <span className="font-medium text-gray-700">
                        {t('requests.detail.priority')}:
                      </span>{' '}
                      {request.priority}
                    </span>
                  )}
                </div>
              )}
              {request.suggestedResponse && (
                <div className="flex flex-col gap-0.5">
                  <span className="text-sm font-medium text-gray-700">
                    {t('requests.detail.suggested')}
                  </span>
                  <p className="whitespace-pre-wrap text-sm">{request.suggestedResponse}</p>
                </div>
              )}
            </section>
          )}

          <div className="flex flex-col gap-1">
            <button
              type="button"
              onClick={() => analyze.mutate()}
              disabled={analyze.isPending}
              className="self-start rounded bg-black px-3 py-2 text-white disabled:opacity-50"
            >
              {analyze.isPending ? t('requests.detail.analyzing') : t('requests.detail.analyze')}
            </button>
            {/* 502 → specific friendly message; any other failure → generic. UI stays alive. */}
            {analyze.isError && (
              <InlineError
                messageKey={
                  analyze.error instanceof AnalyzeUnavailableError
                    ? 'requests.detail.errors.analyzeUnavailable'
                    : 'requests.detail.errors.analyzeFailed'
                }
              />
            )}
          </div>

          <section className="flex flex-col gap-2">
            <label className="flex flex-col gap-1">
              <span className="text-sm font-medium text-gray-700">
                {t('requests.detail.finalResponse')}
              </span>
              <textarea
                rows={5}
                className="rounded border px-2 py-1"
                value={draft}
                onChange={(e) => {
                  setDirty(true)
                  setDraft(e.target.value)
                }}
              />
            </label>
            <button
              type="button"
              onClick={() => save.mutate(draft)}
              // Mirror the backend NotEmpty rule (defence in depth) — can't submit empty.
              disabled={save.isPending || draft.trim() === ''}
              className="self-start rounded bg-black px-3 py-2 text-white disabled:opacity-50"
            >
              {save.isPending ? t('requests.detail.saving') : t('requests.detail.save')}
            </button>
            {save.isError && <InlineError messageKey="requests.detail.errors.saveFailed" />}
          </section>
        </>
      )}
    </article>
  )
}
