import { apiFetch } from './client'
import type { CursorPagedResult, MessageResponse, ServiceResponse } from '../types'

export async function getRoomMessages(
  roomId: string,
  options: { before?: string; limit?: number } = {},
): Promise<ServiceResponse<CursorPagedResult<MessageResponse>>> {
  const params = new URLSearchParams()
  if (options.limit) params.set('limit', String(options.limit))
  if (options.before) params.set('before', options.before)

  const query = params.toString()
  const path = `/api/rooms/${roomId}/messages${query ? `?${query}` : ''}`

  return apiFetch<CursorPagedResult<MessageResponse>>(path)
}
