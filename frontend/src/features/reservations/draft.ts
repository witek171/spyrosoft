import type { Charger } from '../../api/types'
import { nextHalfHour, toDateInputValue, toTimeValue } from '../../lib/dates'

export type ReservationDraft = {
  chargerId: number | null
  date: string
  time: string
  durationHours: number
}

export const reservationDurations: number[] = [1, 2, 3, 4, 5, 6]

export function createDraft(params: URLSearchParams, now: Date): ReservationDraft {
  const requestedStart = params.get('start')
  const parsedStart = requestedStart ? new Date(requestedStart) : null
  const start: Date = parsedStart && !Number.isNaN(parsedStart.getTime()) ? parsedStart : nextHalfHour(now)

  const requestedHours = Number(params.get('hours'))
  const durationHours: number = reservationDurations.includes(requestedHours) ? requestedHours : 1

  return {
    chargerId: null,
    date: toDateInputValue(start),
    time: toTimeValue(start),
    durationHours,
  }
}

export function chargerLabel(charger: Charger): string {
  return `${charger.code} · ${charger.name} (${charger.powerKw} kW)`
}
