import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { chargingWindow } from '../../test/fixtures'
import { renderWithProviders } from '../../test/render'
import { api, problem, server } from '../../test/server'
import { ChargingWindowFinder } from './ChargingWindowFinder'

describe('ChargingWindowFinder', () => {
  it('finds the cleanest window for the selected number of hours', async () => {
    const requestedDurations: (string | null)[] = []
    server.use(
      http.get(api('/api/charging-window'), ({ request }) => {
        const hours = new URL(request.url).searchParams.get('durationHours')
        requestedDurations.push(hours)
        return HttpResponse.json(chargingWindow(Number(hours)))
      }),
    )
    renderWithProviders(<ChargingWindowFinder />)

    await userEvent.click(screen.getByRole('radio', { name: '4 h' }))
    await userEvent.click(screen.getByRole('button', { name: 'Find time' }))

    expect(await screen.findByText('Wed 2 Dec, 01:30')).toBeInTheDocument()
    expect(screen.getByText('Wed 2 Dec, 05:30')).toBeInTheDocument()
    expect(screen.getByText('81.3%')).toBeInTheDocument()
    expect(requestedDurations).toEqual(['4'])
  })

  it('links to the reservation form with the found time', async () => {
    renderWithProviders(<ChargingWindowFinder />)

    await userEvent.click(screen.getByRole('radio', { name: '2 h' }))
    await userEvent.click(screen.getByRole('button', { name: 'Find time' }))

    const link = await screen.findByRole('link', { name: 'Book this time' })
    expect(link).toHaveAttribute('href', `/reservations?start=${encodeURIComponent('2026-12-02T01:30:00Z')}&hours=2`)
  })

  it('does not call the API before the user asks', () => {
    let called = false
    server.use(
      http.get(api('/api/charging-window'), () => {
        called = true
        return HttpResponse.json(chargingWindow(3))
      }),
    )

    renderWithProviders(<ChargingWindowFinder />)

    expect(called).toBe(false)
  })

  it('explains when there is not enough forecast data', async () => {
    server.use(http.get(api('/api/charging-window'), () => problem(422, 'FORECAST_DATA_INSUFFICIENT')))
    renderWithProviders(<ChargingWindowFinder />)

    await userEvent.click(screen.getByRole('radio', { name: '6 h' }))
    await userEvent.click(screen.getByRole('button', { name: 'Find time' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('There is not enough forecast data')
  })
})
