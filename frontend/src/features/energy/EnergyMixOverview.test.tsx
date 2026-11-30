import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { energyMix } from '../../test/fixtures'
import { renderWithProviders } from '../../test/render'
import { api, problem, server } from '../../test/server'
import { EnergyMixOverview } from './EnergyMixOverview'

describe('EnergyMixOverview', () => {
  it('shows the clean energy share for today, tomorrow and the day after', async () => {
    renderWithProviders(<EnergyMixOverview />)

    const today = await screen.findByRole('article', { name: /^Today/ })
    const tomorrow = screen.getByRole('article', { name: /^Tomorrow/ })
    const dayAfter = screen.getByRole('article', { name: /^Day after tomorrow/ })

    expect(within(today).getByText('45.5%')).toBeInTheDocument()
    expect(within(tomorrow).getByText('72.3%')).toBeInTheDocument()
    expect(within(dayAfter).getByText('60.0%')).toBeInTheDocument()
  })

  it('marks only the cleanest day', async () => {
    renderWithProviders(<EnergyMixOverview />)

    const tomorrow = await screen.findByRole('article', { name: /^Tomorrow/ })

    expect(within(tomorrow).getByText('Cleanest day')).toBeInTheDocument()
    expect(screen.getAllByText('Cleanest day')).toHaveLength(1)
  })

  it('warns when the forecast for a day is incomplete', async () => {
    renderWithProviders(<EnergyMixOverview />)

    const dayAfter = await screen.findByRole('article', { name: /^Day after tomorrow/ })

    expect(within(dayAfter).getByText('Incomplete data: 42 of 48 half hours.')).toBeInTheDocument()
  })

  it('shows a clear message when energy data is unavailable and lets the user retry', async () => {
    let calls = 0
    server.use(
      http.get(api('/api/energy-mix'), () => {
        calls++
        return calls === 1 ? problem(503, 'ENERGY_DATA_UNAVAILABLE') : HttpResponse.json(energyMix)
      }),
    )
    renderWithProviders(<EnergyMixOverview />)

    expect(await screen.findByRole('alert')).toHaveTextContent('Energy mix data is temporarily unavailable')

    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))

    expect(await screen.findByRole('article', { name: /^Tomorrow/ })).toBeInTheDocument()
  })
})
