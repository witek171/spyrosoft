import { useState, type FormEvent } from 'react'
import type { Charger } from '../../api/types'
import { ErrorMessage } from '../../components/Feedback'
import { useI18n } from '../../i18n/useI18n'
import { addHours, combineLocalDateTime, halfHourTimes, isInPast, todayInputValue } from '../../lib/dates'
import { formatDateTime, formatTime } from '../../lib/format'
import { chargerLabel, reservationDurations, type ReservationDraft } from './draft'
import { useCreateReservation } from './queries'

type Props = {
  draft: ReservationDraft
  chargers: Charger[]
  onChange: (draft: ReservationDraft) => void
}

export function ReservationForm({ draft, chargers, onChange }: Props) {
  const { t, locale } = useI18n()
  const createReservation = useCreateReservation()
  const [validationError, setValidationError] = useState<string | null>(null)
  const [minDate] = useState<string>(todayInputValue)

  const start: Date = combineLocalDateTime(draft.date, draft.time)
  const end: Date = addHours(start, draft.durationHours)
  const isValidDate: boolean = !Number.isNaN(start.getTime())

  const update = (patch: Partial<ReservationDraft>): void => {
    setValidationError(null)
    createReservation.reset()
    onChange({ ...draft, ...patch })
  }

  const handleSubmit = (event: FormEvent<HTMLFormElement>): void => {
    event.preventDefault()

    if (draft.chargerId === null) {
      setValidationError(t('form.chargerRequired'))
      return
    }
    if (!isValidDate) {
      setValidationError(t('form.dateRequired'))
      return
    }
    if (isInPast(start)) {
      setValidationError(t('errors.RESERVATION_START_IN_PAST'))
      return
    }

    createReservation.mutate({ chargerId: draft.chargerId, start: start.toISOString(), durationHours: draft.durationHours })
  }

  const booked = createReservation.data

  return (
    <form className="card form" onSubmit={handleSubmit} noValidate>
      <h2>{t('form.title')}</h2>

      <label className="field">
        <span>{t('form.charger')}</span>
        <select value={draft.chargerId ?? ''} onChange={(event) => update({ chargerId: Number(event.target.value) })}>
          {chargers.map((charger) => (
            <option key={charger.id} value={charger.id}>
              {chargerLabel(charger)}
            </option>
          ))}
        </select>
      </label>

      <div className="field-row">
        <label className="field">
          <span>{t('form.date')}</span>
          <input
            type="date"
            value={draft.date}
            min={minDate}
            onChange={(event) => update({ date: event.target.value })}
          />
        </label>

        <label className="field">
          <span>{t('form.startTime')}</span>
          <select value={draft.time} onChange={(event) => update({ time: event.target.value })}>
            {halfHourTimes.map((time) => (
              <option key={time} value={time}>
                {time}
              </option>
            ))}
          </select>
        </label>
      </div>

      <label className="field">
        <span>{t('form.duration')}</span>
        <select value={draft.durationHours} onChange={(event) => update({ durationHours: Number(event.target.value) })}>
          {reservationDurations.map((hours) => (
            <option key={hours} value={hours}>
              {t('window.hours', { count: hours })}
            </option>
          ))}
        </select>
      </label>

      {isValidDate && (
        <p className="muted">
          {t('form.summary', { start: formatDateTime(start, locale), end: formatTime(end, locale) })}
        </p>
      )}

      {validationError && (
        <div className="alert alert-error" role="alert">
          {validationError}
        </div>
      )}
      {createReservation.isError && <ErrorMessage error={createReservation.error} />}
      {booked && (
        <div className="alert alert-success" role="status">
          {t('form.success', {
            charger: booked.charger.code,
            start: formatDateTime(booked.start, locale),
            end: formatTime(booked.end, locale),
          })}
        </div>
      )}

      <button type="submit" className="button button-primary" disabled={createReservation.isPending}>
        {createReservation.isPending ? t('form.submitting') : t('form.submit')}
      </button>
    </form>
  )
}
