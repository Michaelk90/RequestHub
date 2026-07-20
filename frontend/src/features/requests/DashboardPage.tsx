import { useTranslation } from 'react-i18next'
import { StatCards } from './StatCards'
import { RequestForm } from './RequestForm'
import { RequestList } from './RequestList'

// The dashboard: page header, the four real KPIs, the create-request card, and the recent
// requests table/cards. All data comes from the real ['requests'] query — no invented
// metrics, trends or date ranges.
export function DashboardPage({ onSelect }: { onSelect: (publicId: string) => void }) {
  const { t } = useTranslation()

  return (
    <div className="flex flex-col gap-6">
      <div>
        <h1 className="text-3xl font-bold text-slate-900">{t('dashboard.title')}</h1>
        <p className="mt-1.5 text-slate-500">{t('dashboard.subtitle')}</p>
      </div>

      <StatCards />
      <RequestForm />
      <RequestList onSelect={onSelect} />
    </div>
  )
}
