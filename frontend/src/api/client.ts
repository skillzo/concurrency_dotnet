import { getToken } from '../lib/tokenStorage'
import type { ServiceResponse } from '../types'

const baseUrl = import.meta.env.VITE_API_URL as string

export class ApiError extends Error {
  statusCode: number

  constructor(message: string, statusCode: number) {
    super(message)
    this.name = 'ApiError'
    this.statusCode = statusCode
  }
}

export async function apiFetch<T>(
  path: string,
  options: RequestInit = {},
  token?: string | null,
): Promise<ServiceResponse<T>> {
  const headers = new Headers(options.headers)

  if (options.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }

  const authToken = token ?? getToken()
  if (authToken) {
    headers.set('Authorization', `Bearer ${authToken}`)
  }

  const response = await fetch(`${baseUrl}${path}`, {
    ...options,
    headers,
  })

  const body = (await response.json()) as ServiceResponse<T>
  return body
}

export function formatValidationErrors(
  data: Record<string, string[]> | null,
): string {
  if (!data) return 'Validation failed.'
  return Object.entries(data)
    .flatMap(([field, messages]) => messages.map((m) => `${field}: ${m}`))
    .join(' ')
}
