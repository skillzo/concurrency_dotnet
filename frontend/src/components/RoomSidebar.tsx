import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { getRooms } from '../api/rooms'
import { useAuth } from '../context/AuthContext'
import type { RoomResponse } from '../types'
import CreateRoomModal from './CreateRoomModal'

interface RoomSidebarProps {
  activeRoomId?: string
}

export default function RoomSidebar({ activeRoomId }: RoomSidebarProps) {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const [rooms, setRooms] = useState<RoomResponse[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [modalOpen, setModalOpen] = useState(false)

  useEffect(() => {
    let cancelled = false

    async function load() {
      setIsLoading(true)
      const res = await getRooms()
      if (cancelled) return

      if (!res.success || !res.data) {
        setError(res.message)
        setIsLoading(false)
        return
      }

      setRooms(res.data)
      setIsLoading(false)
    }

    load()
    return () => {
      cancelled = true
    }
  }, [])

  function handleRoomCreated(room: RoomResponse) {
    setRooms((prev) => [...prev, room])
    navigate(`/chat/${room.id}`)
  }

  return (
    <>
      <aside className="flex h-full w-full max-w-[320px] flex-col border-r border-zinc-200 bg-white md:w-[320px]">
        <header className="flex items-center justify-between border-b border-zinc-200 bg-emerald-700 px-4 py-3 text-white">
          <div>
            <h1 className="text-lg font-semibold">Chat</h1>
            {user && <p className="text-xs text-emerald-100">{user.username}</p>}
          </div>
          <div className="flex gap-2">
            <button
              type="button"
              onClick={() => setModalOpen(true)}
              className="rounded-lg bg-emerald-600 px-2.5 py-1.5 text-xs font-medium hover:bg-emerald-500"
            >
              + New
            </button>
            <button
              type="button"
              onClick={() => {
                logout()
                navigate('/login')
              }}
              className="rounded-lg px-2.5 py-1.5 text-xs font-medium text-emerald-100 hover:bg-emerald-600"
            >
              Logout
            </button>
          </div>
        </header>

        <div className="flex-1 overflow-y-auto">
          {isLoading && (
            <p className="px-4 py-6 text-sm text-zinc-500">Loading rooms…</p>
          )}

          {error && (
            <p className="px-4 py-6 text-sm text-red-600">{error}</p>
          )}

          {!isLoading && !error && rooms.length === 0 && (
            <p className="px-4 py-6 text-sm text-zinc-500">Create your first room.</p>
          )}

          <ul>
            {rooms.map((room) => {
              const active = room.id === activeRoomId
              return (
                <li key={room.id}>
                  <button
                    type="button"
                    onClick={() => navigate(`/chat/${room.id}`)}
                    className={`w-full border-b border-zinc-100 px-4 py-3 text-left transition ${
                      active ? 'bg-emerald-50' : 'hover:bg-zinc-50'
                    }`}
                  >
                    <p className="truncate font-medium text-zinc-900">{room.name}</p>
                  </button>
                </li>
              )
            })}
          </ul>
        </div>
      </aside>

      <CreateRoomModal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        onCreated={handleRoomCreated}
      />
    </>
  )
}
