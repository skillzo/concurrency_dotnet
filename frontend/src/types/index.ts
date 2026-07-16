export const DeliveryStatus = {
  Sent: 0,
  Delivered: 1,
} as const

export type DeliveryStatus = (typeof DeliveryStatus)[keyof typeof DeliveryStatus]

export interface ServiceError {
  code: string
  message: string
  field?: string | null
}

export interface ServiceResponse<T> {
  success: boolean
  message: string
  data: T | null
  statusCode: number
  error?: ServiceError | null
}

export interface CursorPagedResult<T> {
  data: T[]
  hasMore: boolean
  nextCursor: string | null
}

export interface AuthResponse {
  token: string
  userId: string
  username: string
}

export interface MeResponse {
  userId: string
  username: string
}

export interface RoomResponse {
  id: string
  name: string
  type?: number
  lastMessage?: MessagePreview | null
}

export interface MessagePreview {
  id: string
  content: string
  sentAt: string
  senderId: string
  senderUsername: string
}

export interface MessageResponse {
  id: string
  content: string
  sentAt: string
  senderId: string
  senderUsername: string
  deliveryStatus: DeliveryStatus
  sequenceNumber?: number
  clientMessageId?: string
}

export interface StoredUser {
  userId: string
  username: string
}
