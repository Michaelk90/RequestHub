import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { CircleCheck, Inbox, Search, Sparkles } from 'lucide-react'
import { useRequests } from './api'

type Tone = 'primary' | 'warning' | 'info' | 'success'

const toneClasses: Record<Tone, string> = {
  primary: 'bg-blue-50 text-blue-600',
  warning: 'bg-amber-100 text-amber-700',
  info: 'bg-indigo-100 text-indigo-600',
  success: 'bg-green-100 text-green-600',
}

// A single KPI tile: coloured icon chip + label + big value. `value` is a string so it can
// show a number, a skeleton is handled by the parent, and '—' when the count is unknown.
function StatCard({
  label,
  value,
  tone,
  icon,
  loading,
}: {
  label: string
  value: string
  tone: Tone
  icon: ReactNode
  loading: boolean
}) {
  return (
    <article className="flex items-center gap-4 rounded-2xl border border-slate-200 bg-white p-5 shadow-card">
      <span className={`grid h-12 w-12 shrink-0 place-items-center rounded-xl ${toneClasses[tone]}`}>
        {icon}
      </span>
      <div className="min-w-0">
        <div className="text-sm font-semibold text-slate-500">{label}</div>
        {loading ? (
          <div className="mt-1.5 h-7 w-10 animate-pulse rounded bg-slate-200" />
        ) : (
          <div className="mt-0.5 text-3xl font-bold tabular-nums">{value}</div>
        )}
      </div>
    </article>
  )
}

// The four dashboard KPIs, derived entirely from the requests list (no separate endpoint,
// no invented trends/percentages). Shares the ['requests'] query with the table below, so
// this does not trigger a second network call. Unknown statuses still count toward Total.
export function StatCards() {
  const { t } = useTranslation()
  const { data, isLoading, isError } = useRequests()
  const requests = data ?? []

  const count = (status: string) => requests.filter((r) => r.status === status).length
  // On error the value is genuinely unknown → em dash rather than a misleading 0.
  const val = (n: number) => (isError ? '—' : String(n))

  const icon = 'h-6 w-6'
  return (
    <section
      className="grid grid-cols-2 gap-4 xl:grid-cols-4"
      aria-label={t('dashboard.kpis.label')}
    >
      <StatCard
        label={t('dashboard.kpis.total')}
        value={val(requests.length)}
        tone="primary"
        loading={isLoading}
        icon={<Inbox className={icon} aria-hidden="true" />}
      />
      <StatCard
        label={t('dashboard.kpis.new')}
        value={val(count('New'))}
        tone="warning"
        loading={isLoading}
        icon={<Sparkles className={icon} aria-hidden="true" />}
      />
      <StatCard
        label={t('dashboard.kpis.analyzed')}
        value={val(count('Analyzed'))}
        tone="info"
        loading={isLoading}
        icon={<Search className={icon} aria-hidden="true" />}
      />
      <StatCard
        label={t('dashboard.kpis.responded')}
        value={val(count('Responded'))}
        tone="success"
        loading={isLoading}
        icon={<CircleCheck className={icon} aria-hidden="true" />}
      />
    </section>
  )
}
