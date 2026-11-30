import type { DailyEnergyMix } from '../../api/types'
import { useI18n } from '../../i18n/useI18n'
import { parseDateOnly } from '../../lib/dates'
import { formatDate, formatPercent } from '../../lib/format'

type Props = {
  day: DailyEnergyMix
  label: string
  isCleanest: boolean
}

export function DayCard({ day, label, isCleanest }: Props) {
  const { t, locale } = useI18n()
  const date: string = formatDate(parseDateOnly(day.date), locale, { weekday: 'long', day: 'numeric', month: 'long' })

  return (
    <article className={isCleanest ? 'card day-card day-card-cleanest' : 'card day-card'} aria-label={`${label}, ${date}`}>
      <div className="day-card-header">
        <div>
          <h3>{label}</h3>
          <p className="muted">{date}</p>
        </div>
        {isCleanest && <span className="badge badge-success">{t('energy.cleanest')}</span>}
      </div>

      {day.cleanEnergyPercentage === null ? (
        <p className="muted">{t('energy.noData')}</p>
      ) : (
        <>
          <p className="big-number">{formatPercent(day.cleanEnergyPercentage, locale)}</p>
          <p className="muted">{t('energy.cleanShare')}</p>
          <div
            className="progress"
            role="progressbar"
            aria-valuemin={0}
            aria-valuemax={100}
            aria-valuenow={day.cleanEnergyPercentage}
            aria-label={t('energy.cleanShare')}
          >
            <div className="progress-bar" style={{ width: `${Math.min(day.cleanEnergyPercentage, 100)}%` }} />
          </div>
        </>
      )}

      {!day.isComplete && day.intervalCount > 0 && (
        <p className="note-warning">{t('energy.incomplete', { count: day.intervalCount, expected: day.expectedIntervalCount })}</p>
      )}
    </article>
  )
}
