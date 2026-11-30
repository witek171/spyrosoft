import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { Reservation } from '../../api/types'
import { chargers, reservation } from '../../test/fixtures'
import { renderWithProviders } from '../../test/render'
import { api, problem, server } from '../../test/server'
import { MyReservations } from './MyReservations'

describe('MyReservations', () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(new Date('2026-12-01T10:00:00Z'))
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  it('shows an empty state', async () => {
    renderWithProviders(<MyReservations />)

    expect(await screen.findByText('You have no reservations yet.')).toBeInTheDocument()
  })

  it('splits reservations into upcoming and history', async () => {
    server.use(
      http.get(api('/api/reservations'), () =>
        HttpResponse.json([
          reservation({ id: 'upcoming' }),
          reservation({ id: 'cancelled', charger: chargers[1], status: 'Cancelled' }),
          reservation({ id: 'finished', start: '2026-11-30T08:00:00Z', end: '2026-11-30T09:00:00Z', durationHours: 1 }),
        ]),
      ),
    )
    renderWithProviders(<MyReservations />)

    const [upcoming, history] = await screen.findAllByRole('list')

    expect(within(upcoming).getAllByRole('listitem')).toHaveLength(1)
    expect(within(upcoming).getByText('Active')).toBeInTheDocument()
    expect(within(history).getByText('Cancelled')).toBeInTheDocument()
    expect(within(history).getByText('Finished')).toBeInTheDocument()
    expect(within(history).queryByRole('button', { name: 'Cancel' })).not.toBeInTheDocument()
  })

  it('cancels a reservation after confirmation', async () => {
    let current: Reservation = reservation()
    server.use(
      http.get(api('/api/reservations'), () => HttpResponse.json([current])),
      http.post(api(`/api/reservations/${current.id}/cancel`), () => {
        current = { ...current, status: 'Cancelled', cancelledAt: '2026-12-01T10:00:00Z' }
        return HttpResponse.json(current)
      }),
    )
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    renderWithProviders(<MyReservations />)

    await userEvent.click(await screen.findByRole('button', { name: 'Cancel' }))

    expect(await screen.findByText('Cancelled')).toBeInTheDocument()
    expect(screen.getByText('No upcoming reservations.')).toBeInTheDocument()
  })

  it('does nothing when the user does not confirm', async () => {
    let cancelled = false
    server.use(
      http.get(api('/api/reservations'), () => HttpResponse.json([reservation()])),
      http.post(api(`/api/reservations/${reservation().id}/cancel`), () => {
        cancelled = true
        return HttpResponse.json(reservation())
      }),
    )
    vi.spyOn(window, 'confirm').mockReturnValue(false)
    renderWithProviders(<MyReservations />)

    await userEvent.click(await screen.findByRole('button', { name: 'Cancel' }))

    expect(cancelled).toBe(false)
    expect(screen.getByText('Active')).toBeInTheDocument()
  })

  it('shows why a reservation could not be cancelled', async () => {
    server.use(
      http.get(api('/api/reservations'), () => HttpResponse.json([reservation()])),
      http.post(api(`/api/reservations/${reservation().id}/cancel`), () => problem(409, 'RESERVATION_ALREADY_STARTED')),
    )
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    renderWithProviders(<MyReservations />)

    await userEvent.click(await screen.findByRole('button', { name: 'Cancel' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('A reservation that has already started cannot be cancelled.')
  })
})
