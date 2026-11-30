import { request } from './http'
import type { Charger, CreateReservationRequest, Reservation, ScheduleEntry } from './types'

export type ScheduleQuery = {
  chargerId: number
  from: string
  to: string
}

export const reservationsApi = {
  getChargers: (): Promise<Charger[]> => request<Charger[]>('/api/chargers'),

  getMyReservations: (): Promise<Reservation[]> => request<Reservation[]>('/api/reservations'),

  getSchedule: ({ chargerId, from, to }: ScheduleQuery): Promise<ScheduleEntry[]> => {
    const params = new URLSearchParams({ chargerId: String(chargerId), from, to })
    return request<ScheduleEntry[]>(`/api/reservations/schedule?${params}`)
  },

  create: (body: CreateReservationRequest): Promise<Reservation> =>
    request<Reservation>('/api/reservations', { method: 'POST', body: JSON.stringify(body) }),

  cancel: (id: string): Promise<Reservation> =>
    request<Reservation>(`/api/reservations/${id}/cancel`, { method: 'POST' }),
}
