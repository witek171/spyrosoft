import { useState } from 'react'
import { useSearchParams } from 'react-router'
import type { Charger } from '../api/types'
import { ErrorMessage, Loading } from '../components/Feedback'
import { useI18n } from '../i18n/useI18n'
import { toDateInputValue, toTimeValue } from '../lib/dates'
import { createDraft, type ReservationDraft } from '../features/reservations/draft'
import { MyReservations } from '../features/reservations/MyReservations'
import { useChargers } from '../features/reservations/queries'
import { ReservationCalendar } from '../features/reservations/ReservationCalendar'
import { ReservationForm } from '../features/reservations/ReservationForm'

export function ReservationsPage() {
  const { t } = useI18n()
  const [searchParams] = useSearchParams()
  const chargers = useChargers()
  const [draft, setDraft] = useState<ReservationDraft>(() => createDraft(searchParams, new Date()))

  const chargerList: Charger[] = chargers.data ?? []
  const selectedChargerId: number | null = draft.chargerId ?? chargerList[0]?.id ?? null
  const selectedCharger: Charger | undefined = chargerList.find((charger) => charger.id === selectedChargerId)
  const effectiveDraft: ReservationDraft = { ...draft, chargerId: selectedChargerId }

  const handleSlotSelect = (start: Date): void => {
    setDraft((current) => ({ ...current, date: toDateInputValue(start), time: toTimeValue(start) }))
  }

  return (
    <div className="stack-lg">
      <header className="page-header">
        <h1>{t('reservations.title')}</h1>
        <p className="muted">{t('reservations.description')}</p>
      </header>

      {chargers.isPending && <Loading />}
      {chargers.isError && <ErrorMessage error={chargers.error} onRetry={() => chargers.refetch()} />}

      {chargers.isSuccess && (
        <div className="reservations-layout">
          <ReservationForm draft={effectiveDraft} chargers={chargerList} onChange={setDraft} />
          <ReservationCalendar
            charger={selectedCharger}
            selectedDate={draft.date}
            selectedTime={draft.time}
            durationHours={draft.durationHours}
            onSlotSelect={handleSlotSelect}
          />
        </div>
      )}

      <MyReservations />
    </div>
  )
}
