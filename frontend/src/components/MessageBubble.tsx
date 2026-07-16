import { DeliveryStatus, type DeliveryStatus as DeliveryStatusType } from '../types'

interface MessageBubbleProps {
  content: string
  senderUsername: string
  sentAt: string
  isOwn: boolean
  deliveryStatus?: DeliveryStatusType
}

function formatTime(iso: string) {
  return new Date(iso).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })
}

function deliveryLabel(status: DeliveryStatusType) {
  return status === DeliveryStatus.Delivered ? 'Delivered' : 'Sent'
}

export default function MessageBubble({
  content,
  senderUsername,
  sentAt,
  isOwn,
  deliveryStatus,
}: MessageBubbleProps) {
  return (
    <div className={`flex ${isOwn ? 'justify-end' : 'justify-start'}`}>
      <div
        className={`max-w-[75%] rounded-2xl px-3 py-2 shadow-sm ${
          isOwn
            ? 'rounded-br-md bg-emerald-600 text-white'
            : 'rounded-bl-md bg-white text-zinc-900'
        }`}
      >
        {!isOwn && (
          <p className="mb-0.5 text-xs font-semibold text-emerald-700">{senderUsername}</p>
        )}
        <p className="whitespace-pre-wrap break-words text-sm">{content}</p>
        <div
          className={`mt-1 flex items-center gap-1.5 text-[10px] ${
            isOwn ? 'justify-end text-emerald-100' : 'text-zinc-400'
          }`}
        >
          <span>{formatTime(sentAt)}</span>
          {isOwn && deliveryStatus !== undefined && (
            <span className="opacity-80">{deliveryLabel(deliveryStatus)}</span>
          )}
        </div>
      </div>
    </div>
  )
}
