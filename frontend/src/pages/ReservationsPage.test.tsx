import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { CreateReservationRequest } from '../api/types'
import { reservation } from '../test/fixtures'
import { renderWithProviders } from '../test/render'
import { api, problem, server } from '../test/server'
import { ReservationsPage } from './ReservationsPage'

vi.mock('../features/reservations/ReservationCalendar', () => ({
  ReservationCalendar: () => <div data-testid="calendar" />,
}))

const now = new Date('2026-12-01T10:00:00Z')

describe('ReservationsPage', () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(now)
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  it('pre-fills the form from a recommended charging window', async () => {
    renderWithProviders(<ReservationsPage />, '/reservations?start=2026-12-02T14:00:00Z&hours=2')

    expect(await screen.findByLabelText('Charger')).toHaveDisplayValue("LDN-01 · London King's Cross (150 kW)")
    expect(screen.getByLabelText('Date')).toHaveValue('2026-12-02')
    expect(screen.getByLabelText('Start time')).toHaveValue('14:00')
    expect(screen.getByLabelText('Duration')).toHaveValue('2')
  })

  it('books the selected charger and shows a confirmation', async () => {
    let body: CreateReservationRequest | null = null
    server.use(
      http.post(api('/api/reservations'), async ({ request }) => {
        body = (await request.json()) as CreateReservationRequest
        return HttpResponse.json(reservation({ start: body.start, end: '2026-12-02T17:00:00Z', durationHours: 3 }), { status: 201 })
      }),
    )
    renderWithProviders(<ReservationsPage />, '/reservations?start=2026-12-02T14:00:00Z&hours=2')

    await userEvent.selectOptions(await screen.findByLabelText('Charger'), 'MAN-01 · Manchester Piccadilly (22 kW)')
    await userEvent.selectOptions(screen.getByLabelText('Duration'), '3 h')
    await userEvent.click(screen.getByRole('button', { name: 'Book' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Booked LDN-01: Wed 2 Dec, 14:00 - 17:00.')
    expect(body).toEqual({ chargerId: 2, start: '2026-12-02T14:00:00.000Z', durationHours: 3 })
  })

  it('explains when the charger is already booked', async () => {
    server.use(http.post(api('/api/reservations'), () => problem(409, 'RESERVATION_SLOT_TAKEN')))
    renderWithProviders(<ReservationsPage />, '/reservations?start=2026-12-02T14:00:00Z&hours=2')

    await userEvent.click(await screen.findByRole('button', { name: 'Book' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('This charger is already booked for part of that time.')
  })

  it('does not send a reservation that starts in the past', async () => {
    let posted = false
    server.use(
      http.post(api('/api/reservations'), () => {
        posted = true
        return HttpResponse.json(reservation(), { status: 201 })
      }),
    )
    renderWithProviders(<ReservationsPage />, '/reservations?start=2026-12-01T08:00:00Z&hours=1')

    await userEvent.click(await screen.findByRole('button', { name: 'Book' }))

    expect(screen.getByRole('alert')).toHaveTextContent('A reservation cannot start in the past.')
    expect(posted).toBe(false)
  })

  it('clears the error when the user changes the form', async () => {
    renderWithProviders(<ReservationsPage />, '/reservations?start=2026-12-01T08:00:00Z&hours=1')

    await userEvent.click(await screen.findByRole('button', { name: 'Book' }))
    expect(screen.getByRole('alert')).toBeInTheDocument()

    await userEvent.selectOptions(screen.getByLabelText('Start time'), '12:00')

    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })
})
