import { apiFetch } from './client'
import type { RoomResponse, ServiceResponse } from '../types'

export async function getRooms(): Promise<ServiceResponse<RoomResponse[]>> {
  return apiFetch<RoomResponse[]>('/api/rooms')
}

export async function createRoom(
  name: string,
): Promise<ServiceResponse<RoomResponse>> {
  return apiFetch<RoomResponse>('/api/rooms', {
    method: 'POST',
    body: JSON.stringify({ name }),
  })
}
