import { getUserId } from '../lib/userId'

export const apiBaseUrl: string = import.meta.env.VITE_API_URL ?? 'http://localhost:5204'

type ProblemDetails = {
  code?: string
  detail?: string
}

export class ApiError extends Error {
  readonly status: number
  readonly code: string

  constructor(status: number, code: string, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
  }
}

export async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  headers.set('Accept', 'application/json')
  headers.set('X-User-Id', getUserId())
  if (init.body !== undefined) {
    headers.set('Content-Type', 'application/json')
  }

  let response: Response
  try {
    response = await fetch(`${apiBaseUrl}${path}`, { ...init, headers })
  } catch {
    throw new ApiError(0, 'NETWORK_ERROR', 'Could not reach the server.')
  }

  if (!response.ok) {
    const problem: ProblemDetails | null = await response.json().catch(() => null)
    throw new ApiError(response.status, problem?.code ?? 'UNKNOWN_ERROR', problem?.detail ?? response.statusText)
  }

  return (await response.json()) as T
}
