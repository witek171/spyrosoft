import type { Reservation } from '../../api/types'
import { ErrorMessage, Loading } from '../../components/Feedback'
import { useI18n } from '../../i18n/useI18n'
import type { TranslationKey } from '../../i18n/translations'
import { downloadFile, reservationsToCsv, reservationToIcs } from '../../lib/export'
import { formatDate, formatTime } from '../../lib/format'
import { useNow } from '../../lib/useNow'
import { useCancelReservation, useMyReservations } from './queries'

type DisplayStatus = 'active' | 'cancelled' | 'finished'

function displayStatus(reservation: Reservation, now: number): DisplayStatus {
  if (reservation.status === 'Cancelled') {
    return 'cancelled'
  }
  return Date.parse(reservation.end) <= now ? 'finished' : 'active'
}

export function MyReservations() {
  const { t } = useI18n()
  const reservations = useMyReservations()
  const cancelReservation = useCancelReservation()
  const now: number = useNow()

  if (reservations.isPending) {
    return <Loading />
  }

  if (reservations.isError) {
    return <ErrorMessage error={reservations.error} onRetry={() => reservations.refetch()} />
  }

  const all: Reservation[] = reservations.data
  const upcoming: Reservation[] = all
    .filter((r) => displayStatus(r, now) === 'active')
    .sort((a, b) => Date.parse(a.start) - Date.parse(b.start))
  const history: Reservation[] = all.filter((r) => displayStatus(r, now) !== 'active')

  const handleCancel = (reservation: Reservation): void => {
    if (window.confirm(t('mine.cancelConfirm'))) {
      cancelReservation.mutate(reservation.id)
    }
  }

  return (
    <section className="card stack">
      <div className="section-header">
        <h2>{t('mine.title')}</h2>
        {all.length > 0 && (
          <button
            type="button"
            className="button button-small"
            onClick={() => downloadFile('reservations.csv', reservationsToCsv(all), 'text/csv;charset=utf-8')}
          >
            {t('mine.exportCsv')}
          </button>
        )}
      </div>

      {cancelReservation.isError && <ErrorMessage error={cancelReservation.error} />}

      {all.length === 0 ? (
        <p className="muted">{t('mine.empty')}</p>
      ) : (
        <>
          <div>
            <h3>{t('mine.upcoming')}</h3>
            {upcoming.length === 0 ? (
              <p className="muted">{t('mine.noUpcoming')}</p>
            ) : (
              <ReservationList
                items={upcoming}
                now={now}
                onCancel={handleCancel}
                cancellingId={cancelReservation.isPending ? cancelReservation.variables : undefined}
              />
            )}
          </div>
          {history.length > 0 && (
            <div>
              <h3>{t('mine.history')}</h3>
              <ReservationList items={history} now={now} />
            </div>
          )}
        </>
      )}
    </section>
  )
}

type ListProps = {
  items: Reservation[]
  now: number
  onCancel?: (reservation: Reservation) => void
  cancellingId?: string
}

const statusKeys: Record<DisplayStatus, TranslationKey> = {
  active: 'mine.status.active',
  cancelled: 'mine.status.cancelled',
  finished: 'mine.status.finished',
}

const statusBadges: Record<DisplayStatus, string> = {
  active: 'badge badge-success',
  cancelled: 'badge badge-muted',
  finished: 'badge badge-muted',
}

function ReservationList({ items, now, onCancel, cancellingId }: ListProps) {
  const { t, locale } = useI18n()

  return (
    <ul className="reservation-list">
      {items.map((reservation) => {
        const status: DisplayStatus = displayStatus(reservation, now)
        const canCancel: boolean = status === 'active' && Date.parse(reservation.start) > now

        return (
          <li key={reservation.id} className="reservation-item">
            <div>
              <strong>
                {reservation.charger.code} · {reservation.charger.name}
              </strong>
              <p className="muted small">{reservation.charger.location}</p>
            </div>
            <div>
              <p>{formatDate(reservation.start, locale, { weekday: 'short', day: 'numeric', month: 'long' })}</p>
              <p className="muted small">
                {formatTime(reservation.start, locale)} - {formatTime(reservation.end, locale)} ({t('window.hours', { count: reservation.durationHours })})
              </p>
            </div>
            <div className="reservation-actions">
              <span className={statusBadges[status]}>{t(statusKeys[status])}</span>
              {status === 'active' && (
                <button
                  type="button"
                  className="button button-small"
                  onClick={() => downloadFile(`reservation-${reservation.charger.code}.ics`, reservationToIcs(reservation), 'text/calendar')}
                >
                  {t('mine.addToCalendar')}
                </button>
              )}
              {canCancel && onCancel && (
                <button
                  type="button"
                  className="button button-small button-danger"
                  onClick={() => onCancel(reservation)}
                  disabled={cancellingId === reservation.id}
                >
                  {t('mine.cancel')}
                </button>
              )}
            </div>
          </li>
        )
      })}
    </ul>
  )
}
