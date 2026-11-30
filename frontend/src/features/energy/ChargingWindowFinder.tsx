import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import type { ChargingWindow } from '../../api/types'
import { ErrorMessage, Loading } from '../../components/Feedback'
import { useI18n } from '../../i18n/useI18n'
import { formatDateTime, formatPercent, userTimeZone } from '../../lib/format'
import { CleanEnergyTimeline } from './CleanEnergyTimeline'
import { useChargingWindow } from './queries'

const durations: number[] = [1, 2, 3, 4, 5, 6]

export function ChargingWindowFinder() {
  const { t } = useI18n()
  const [selectedHours, setSelectedHours] = useState<number>(3)
  const [requestedHours, setRequestedHours] = useState<number | null>(null)
  const chargingWindow = useChargingWindow(requestedHours)

  const handleSubmit = (event: FormEvent<HTMLFormElement>): void => {
    event.preventDefault()
    setRequestedHours(selectedHours)
  }

  return (
    <section className="card stack">
      <div>
        <h2>{t('window.title')}</h2>
        <p className="muted">{t('window.description')}</p>
      </div>

      <form className="window-form" onSubmit={handleSubmit}>
        <fieldset className="segmented">
          <legend>{t('window.duration')}</legend>
          {durations.map((hours) => (
            <label key={hours} className={hours === selectedHours ? 'segment segment-active' : 'segment'}>
              <input
                type="radio"
                name="duration"
                value={hours}
                checked={hours === selectedHours}
                onChange={() => setSelectedHours(hours)}
              />
              {t('window.hours', { count: hours })}
            </label>
          ))}
        </fieldset>
        <button type="submit" className="button button-primary">
          {t('window.find')}
        </button>
      </form>

      {requestedHours !== null && chargingWindow.isPending && <Loading />}
      {chargingWindow.isError && <ErrorMessage error={chargingWindow.error} />}
      {chargingWindow.isSuccess && <WindowResult window={chargingWindow.data} />}

      <CleanEnergyTimeline highlight={chargingWindow.data} />
    </section>
  )
}

function WindowResult({ window }: { window: ChargingWindow }) {
  const { t, locale } = useI18n()
  const bookingLink: string = `/reservations?start=${encodeURIComponent(window.start)}&hours=${window.durationHours}`

  return (
    <div className="result" aria-live="polite">
      <dl className="result-grid">
        <div>
          <dt>{t('window.start')}</dt>
          <dd>{formatDateTime(window.start, locale)}</dd>
        </div>
        <div>
          <dt>{t('window.end')}</dt>
          <dd>{formatDateTime(window.end, locale)}</dd>
        </div>
        <div>
          <dt>{t('window.cleanShare')}</dt>
          <dd className="result-highlight">{formatPercent(window.cleanEnergyPercentage, locale)}</dd>
        </div>
      </dl>
      <div className="result-footer">
        <p className="muted small">{t('common.timezoneNote', { zone: userTimeZone() })}</p>
        <Link to={bookingLink} className="button">
          {t('window.book')}
        </Link>
      </div>
    </div>
  )
}
