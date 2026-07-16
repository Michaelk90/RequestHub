import { useTranslation } from 'react-i18next'
import { useRequests, type RequestItem } from './api'

// Small status badge. Colours are purely cosmetic; the label is translated.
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
      {/* Fall back to the raw status if a translation is missing. */}
      {t(`requests.status.${status}`, { defaultValue: status })}
    </span>
  )
}

function RequestRow({ request }: { request: RequestItem }) {
  return (
    <li className="flex flex-col gap-1 rounded border px-3 py-2">
      <div className="flex items-center justify-between gap-2">
        <span className="font-medium">{request.title}</span>
        <StatusBadge status={request.status} />
      </div>
      {/* category / priority come from AI analysis — shown only once they exist. */}
      {(request.category || request.priority) && (
        <div className="flex gap-2 text-xs text-gray-600">
          {request.category && <span>{request.category}</span>}
          {request.category && request.priority && <span>·</span>}
          {request.priority && <span>{request.priority}</span>}
        </div>
      )}
    </li>
  )
}

export function RequestList() {
  const { t } = useTranslation()
  const { data: requests = [], isLoading } = useRequests()

  // Basic loading/empty handling; polished states are #10.
  if (isLoading) return <p className="text-sm text-gray-500">{t('requests.list.loading')}</p>
  if (requests.length === 0) return <p className="text-sm text-gray-500">{t('requests.list.empty')}</p>

  return (
    <ul className="flex flex-col gap-2">
      {requests.map((r) => (
        <RequestRow key={r.publicId} request={r} />
      ))}
    </ul>
  )
}
