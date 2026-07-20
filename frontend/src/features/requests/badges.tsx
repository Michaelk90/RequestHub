import { useTranslation } from 'react-i18next'

// Small presentational primitives for the requests feature. Kept local (not a shared UI
// library — that's omitted on purpose) so the table, KPIs and detail all render statuses,
// priorities and empty values identically. Colour is never the only signal: every badge
// carries a translated text label.

// The em dash shown wherever a nullable field (category / priority) has no value.
export function EmptyValue() {
  return <span className="text-slate-400">—</span>
}

// Status pill. Colours follow the design system (New = amber, Analyzed = indigo,
// Responded = green); any unknown status falls back to a neutral slate pill so a new
// backend status never breaks the UI.
export function StatusBadge({ status }: { status: string }) {
  const { t } = useTranslation()
  const tone =
    status === 'Responded'
      ? 'bg-green-100 text-green-800'
      : status === 'Analyzed'
        ? 'bg-indigo-100 text-indigo-800'
        : status === 'New'
          ? 'bg-amber-100 text-amber-800'
          : 'bg-slate-100 text-slate-600'
  return (
    <span
      className={`inline-flex items-center rounded-full px-2.5 py-1 text-xs font-semibold ${tone}`}
    >
      {t(`requests.status.${status}`, { defaultValue: status })}
    </span>
  )
}

// Priority pill with a coloured dot (low = green, medium = amber, high = red). The label is
// translated with a fallback to the raw value; a null/absent priority renders an em dash.
export function PriorityBadge({ priority }: { priority?: string | null }) {
  const { t } = useTranslation()
  if (!priority) return <EmptyValue />
  const dot =
    priority === 'High'
      ? 'bg-red-500'
      : priority === 'Medium'
        ? 'bg-amber-500'
        : priority === 'Low'
          ? 'bg-green-500'
          : 'bg-slate-400'
  return (
    <span className="inline-flex items-center gap-1.5 rounded-full border border-slate-200 bg-slate-50 px-2.5 py-1 text-xs font-semibold text-slate-600">
      <i className={`h-1.5 w-1.5 rounded-full ${dot}`} aria-hidden="true" />
      {t(`requests.priority.${priority}`, { defaultValue: priority })}
    </span>
  )
}

// Category chip (neutral). Absent category renders an em dash.
export function CategoryBadge({ category }: { category?: string | null }) {
  if (!category) return <EmptyValue />
  return (
    <span className="inline-flex items-center rounded-full bg-slate-100 px-2.5 py-1 text-xs font-semibold text-slate-600">
      {category}
    </span>
  )
}
