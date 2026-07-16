import { apiFetch } from './client'
import type { AuthResponse, MeResponse, ServiceResponse } from '../types'

export async function register(
  username: string,
  email: string,
  password: string,
): Promise<ServiceResponse<AuthResponse>> {
  return apiFetch<AuthResponse>('/api/auth/register', {
    method: 'POST',
    body: JSON.stringify({ username, email, password }),
  })
}

export async function login(
  email: string,
  password: string,
): Promise<ServiceResponse<AuthResponse>> {
  return apiFetch<AuthResponse>('/api/auth/login', {
    method: 'POST',
    body: JSON.stringify({ email, password }),
  })
}

export async function me(
  token: string,
): Promise<ServiceResponse<MeResponse>> {
  return apiFetch<MeResponse>('/api/auth/me', {}, token)
}
