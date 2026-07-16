import MessageList from './MessageList'

interface ChatPanelProps {
  roomId: string
  roomName: string
  currentUserId: string
}

export default function ChatPanel({ roomId, roomName, currentUserId }: ChatPanelProps) {
  return (
    <div className="flex h-full flex-col bg-[#e5ddd5]">
      <header className="flex items-center border-b border-zinc-200 bg-emerald-700 px-4 py-3 text-white">
        <h2 className="text-lg font-medium">{roomName}</h2>
      </header>

      <MessageList roomId={roomId} currentUserId={currentUserId} />

      <footer className="border-t border-zinc-200 bg-zinc-100 px-4 py-3">
        <div className="flex gap-2">
          <textarea
            disabled
            placeholder="Send via SignalR in Stage 4…"
            rows={1}
            className="flex-1 resize-none rounded-lg border border-zinc-300 bg-zinc-50 px-3 py-2 text-sm text-zinc-500 outline-none"
          />
          <button
            type="button"
            disabled
            className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-medium text-white opacity-50"
          >
            Send
          </button>
        </div>
      </footer>
    </div>
  )
}
