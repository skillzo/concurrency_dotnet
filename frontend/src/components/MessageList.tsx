import { useEffect, useRef, useState } from 'react'
import { getRoomMessages } from '../api/messages'
import type { MessageResponse } from '../types'
import MessageBubble from './MessageBubble'

interface MessageListProps {
  roomId: string
  currentUserId: string
}

export default function MessageList({ roomId, currentUserId }: MessageListProps) {
  const [messages, setMessages] = useState<MessageResponse[]>([])
  const [hasMore, setHasMore] = useState(false)
  const [nextCursor, setNextCursor] = useState<string | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [isLoadingMore, setIsLoadingMore] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const containerRef = useRef<HTMLDivElement>(null)
  const bottomRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    let cancelled = false

    async function loadInitial() {
      setIsLoading(true)
      setError(null)
      setMessages([])

      const res = await getRoomMessages(roomId, { limit: 50 })
      if (cancelled) return

      if (!res.success || !res.data) {
        setError(res.message)
        setIsLoading(false)
        return
      }

      setMessages(res.data.data)
      setHasMore(res.data.hasMore)
      setNextCursor(res.data.nextCursor)
      setIsLoading(false)
    }

    loadInitial()
    return () => {
      cancelled = true
    }
  }, [roomId])

  useEffect(() => {
    if (!isLoading && messages.length > 0) {
      bottomRef.current?.scrollIntoView()
    }
  }, [roomId, isLoading, messages.length])

  async function loadOlder() {
    if (!hasMore || !nextCursor || isLoadingMore) return

    setIsLoadingMore(true)
    const container = containerRef.current
    const prevHeight = container?.scrollHeight ?? 0

    const res = await getRoomMessages(roomId, { limit: 50, before: nextCursor })
    setIsLoadingMore(false)

    if (!res.success || !res.data) return

    setMessages((prev) => [...res.data!.data, ...prev])
    setHasMore(res.data.hasMore)
    setNextCursor(res.data.nextCursor)

    requestAnimationFrame(() => {
      if (container) {
        container.scrollTop = container.scrollHeight - prevHeight
      }
    })
  }

  function handleScroll() {
    const el = containerRef.current
    if (!el || el.scrollTop > 80) return
    loadOlder()
  }

  if (isLoading) {
    return (
      <div className="flex flex-1 items-center justify-center">
        <p className="text-sm text-zinc-500">Loading messages…</p>
      </div>
    )
  }

  if (error) {
    return (
      <div className="flex flex-1 items-center justify-center px-4">
        <p className="text-sm text-red-600">{error}</p>
      </div>
    )
  }

  if (messages.length === 0) {
    return (
      <div className="flex flex-1 items-center justify-center px-4">
        <p className="text-sm text-zinc-500">No messages yet. Send one via SignalR (Stage 4).</p>
      </div>
    )
  }

  return (
    <div
      ref={containerRef}
      onScroll={handleScroll}
      className="flex-1 overflow-y-auto px-4 py-4"
    >
      {isLoadingMore && (
        <p className="mb-3 text-center text-xs text-zinc-400">Loading older…</p>
      )}
      <div className="space-y-3">
        {messages.map((msg) => (
          <MessageBubble
            key={msg.id}
            content={msg.content}
            senderUsername={msg.senderUsername}
            sentAt={msg.sentAt}
            isOwn={msg.senderId === currentUserId}
            deliveryStatus={msg.deliveryStatus}
          />
        ))}
      </div>
      <div ref={bottomRef} />
    </div>
  )
}
