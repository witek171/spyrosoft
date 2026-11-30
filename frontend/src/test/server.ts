import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { apiBaseUrl } from '../api/http'
import { chargers, chargingWindow, energyIntervals, energyMix } from './fixtures'

export const api = (path: string): string => `${apiBaseUrl}${path}`

export function problem(status: number, code: string) {
  return HttpResponse.json({ status, code, detail: code }, { status, headers: { 'Content-Type': 'application/problem+json' } })
}

export const server = setupServer(
  http.get(api('/api/energy-mix'), () => HttpResponse.json(energyMix)),
  http.get(api('/api/energy-mix/intervals'), () => HttpResponse.json(energyIntervals)),
  http.get(api('/api/charging-window'), ({ request }) => {
    const hours = Number(new URL(request.url).searchParams.get('durationHours'))
    return HttpResponse.json(chargingWindow(hours))
  }),
  http.get(api('/api/chargers'), () => HttpResponse.json(chargers)),
  http.get(api('/api/reservations'), () => HttpResponse.json([])),
  http.get(api('/api/reservations/schedule'), () => HttpResponse.json([])),
)
