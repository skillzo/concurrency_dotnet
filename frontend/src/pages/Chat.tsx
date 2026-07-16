import { useParams } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'
import ChatPanel from '../components/ChatPanel'
import RoomSidebar from '../components/RoomSidebar'
import { useEffect, useState } from 'react'
import { getRooms } from '../api/rooms'

export default function Chat() {
  const { roomId } = useParams<{ roomId?: string }>()
  const { user } = useAuth()
  const [activeRoomName, setActiveRoomName] = useState<string | null>(null)

  useEffect(() => {
    if (!roomId) {
      setActiveRoomName(null)
      return
    }

    let cancelled = false

    getRooms().then((res) => {
      if (cancelled || !res.success || !res.data) return
      const room = res.data.find((r) => r.id === roomId)
      setActiveRoomName(room?.name ?? 'Room')
    })

    return () => {
      cancelled = true
    }
  }, [roomId])

  return (
    <div className="flex h-screen overflow-hidden">
      <RoomSidebar activeRoomId={roomId} />

      <main className="flex flex-1 flex-col">
        {roomId && user && activeRoomName ? (
          <ChatPanel
            roomId={roomId}
            roomName={activeRoomName}
            currentUserId={user.userId}
          />
        ) : (
          <div className="flex flex-1 items-center justify-center bg-[#e5ddd5]">
            <p className="text-zinc-600">Pick a room to start chatting</p>
          </div>
        )}
      </main>
    </div>
  )
}
