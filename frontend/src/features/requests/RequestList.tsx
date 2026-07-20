import { useTranslation } from 'react-i18next'
import { ArrowRight, Inbox } from 'lucide-react'
import { useRequests, type RequestItem } from './api'
import { ErrorState } from './states'
import { CategoryBadge, PriorityBadge, StatusBadge } from './badges'

// A keyboard-focusable action that opens a request's detail. publicId is the only identity
// passed up — the internal numeric id never reaches the client.
function ViewDetails({
  publicId,
  onSelect,
}: {
  publicId: string
  onSelect: (publicId: string) => void
}) {
  const { t } = useTranslation()
  return (
    <button
      type="button"
      onClick={() => onSelect(publicId)}
      className="inline-flex items-center gap-1 text-sm font-semibold text-blue-600 hover:text-blue-700 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500/50"
    >
      {t('dashboard.table.view')}
      <ArrowRight className="h-4 w-4" aria-hidden="true" />
    </button>
  )
}

// Discreet loading skeleton (a few shimmering rows) — matches spec "skeletons discretos".
function TableSkeleton() {
  return (
    <div className="flex flex-col gap-3" aria-hidden="true">
      {[0, 1, 2].map((i) => (
        <div key={i} className="h-12 animate-pulse rounded-xl bg-slate-100" />
      ))}
    </div>
  )
}

function EmptyState() {
  const { t } = useTranslation()
  return (
    <div className="flex flex-col items-center gap-2 py-10 text-center">
      <span className="grid h-12 w-12 place-items-center rounded-full bg-slate-100 text-slate-400">
        <Inbox className="h-6 w-6" aria-hidden="true" />
      </span>
      <p className="text-sm font-medium text-slate-600">{t('requests.list.empty')}</p>
      <p className="text-sm text-slate-400">{t('dashboard.table.emptyHint')}</p>
    </div>
  )
}

function DesktopTable({
  requests,
  onSelect,
}: {
  requests: RequestItem[]
  onSelect: (publicId: string) => void
}) {
  const { t } = useTranslation()
  const th = 'px-3 py-3 text-left text-xs font-semibold uppercase tracking-wide text-slate-500'
  return (
    <div className="hidden overflow-x-auto md:block">
      <table className="w-full border-collapse">
        <thead>
          <tr className="border-b border-slate-200">
            <th className={th}>{t('dashboard.table.title')}</th>
            <th className={th}>{t('dashboard.table.category')}</th>
            <th className={th}>{t('dashboard.table.priority')}</th>
            <th className={th}>{t('dashboard.table.status')}</th>
            <th className={`${th} text-right`}>{t('dashboard.table.action')}</th>
          </tr>
        </thead>
        <tbody>
          {requests.map((r) => (
            <tr key={r.publicId} className="border-b border-slate-100 last:border-0">
              <td className="px-3 py-4 align-middle font-semibold text-slate-800">{r.title}</td>
              <td className="px-3 py-4 align-middle">
                <CategoryBadge category={r.category} />
              </td>
              <td className="px-3 py-4 align-middle">
                <PriorityBadge priority={r.priority} />
              </td>
              <td className="px-3 py-4 align-middle">
                <StatusBadge status={r.status} />
              </td>
              <td className="px-3 py-4 text-right align-middle">
                <ViewDetails publicId={r.publicId} onSelect={onSelect} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

function MobileCards({
  requests,
  onSelect,
}: {
  requests: RequestItem[]
  onSelect: (publicId: string) => void
}) {
  return (
    <div className="flex flex-col gap-3 md:hidden">
      {requests.map((r) => (
        <article key={r.publicId} className="rounded-xl border border-slate-200 p-4">
          <div className="flex items-start justify-between gap-3">
            <div className="font-semibold text-slate-800">{r.title}</div>
            <StatusBadge status={r.status} />
          </div>
          <div className="mt-3 flex flex-wrap items-center gap-2">
            <CategoryBadge category={r.category} />
            <PriorityBadge priority={r.priority} />
          </div>
          <div className="mt-3">
            <ViewDetails publicId={r.publicId} onSelect={onSelect} />
          </div>
        </article>
      ))}
    </div>
  )
}

export function RequestList({ onSelect }: { onSelect: (publicId: string) => void }) {
  const { t } = useTranslation()
  const { data: requests = [], isLoading, isError, refetch } = useRequests()

  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-card sm:p-6">
      <div className="mb-5">
        <h2 className="text-lg font-bold text-slate-900">{t('dashboard.table.heading')}</h2>
        <p className="mt-1 text-sm text-slate-500">{t('dashboard.table.subtitle')}</p>
      </div>

      {isLoading ? (
        <TableSkeleton />
      ) : isError ? (
        <ErrorState messageKey="requests.errors.loadFailed" onRetry={() => void refetch()} />
      ) : requests.length === 0 ? (
        <EmptyState />
      ) : (
        <>
          <DesktopTable requests={requests} onSelect={onSelect} />
          <MobileCards requests={requests} onSelect={onSelect} />
        </>
      )}
    </section>
  )
}
