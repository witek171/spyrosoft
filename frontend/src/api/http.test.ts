import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { chargers } from '../test/fixtures'
import { api, problem, server } from '../test/server'
import { ApiError, request } from './http'
import type { Charger } from './types'

const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/

describe('request', () => {
  it('sends the same anonymous user id with every request', async () => {
    const userIds: (string | null)[] = []
    server.use(
      http.get(api('/api/chargers'), ({ request: req }) => {
        userIds.push(req.headers.get('X-User-Id'))
        return HttpResponse.json(chargers)
      }),
    )

    const result = await request<Charger[]>('/api/chargers')
    await request<Charger[]>('/api/chargers')

    expect(result).toEqual(chargers)
    expect(userIds[0]).toMatch(uuidPattern)
    expect(userIds[1]).toBe(userIds[0])
  })

  it('turns problem details into an ApiError with the backend error code', async () => {
    server.use(http.get(api('/api/chargers'), () => problem(409, 'RESERVATION_SLOT_TAKEN')))

    const error: unknown = await request('/api/chargers').catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 409, code: 'RESERVATION_SLOT_TAKEN' })
  })

  it('uses a generic code when the error response has no body', async () => {
    server.use(http.get(api('/api/chargers'), () => new HttpResponse(null, { status: 500 })))

    await expect(request('/api/chargers')).rejects.toMatchObject({ status: 500, code: 'UNKNOWN_ERROR' })
  })

  it('reports network failures', async () => {
    server.use(http.get(api('/api/chargers'), () => HttpResponse.error()))

    await expect(request('/api/chargers')).rejects.toMatchObject({ status: 0, code: 'NETWORK_ERROR' })
  })
})
