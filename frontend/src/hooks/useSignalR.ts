import {
  HubConnection,
  HubConnectionState,
} from '@microsoft/signalr'
import { useEffect, useRef, useState } from 'react'
import { createHubConnection } from '../lib/signalr'

export type HubStatus = 'disconnected' | 'connecting' | 'connected' | 'reconnecting'

export function useSignalR(token: string | null) {
  const [connection, setConnection] = useState<HubConnection | null>(null)
  const [status, setStatus] = useState<HubStatus>('disconnected')
  const connectionRef = useRef<HubConnection | null>(null)

  useEffect(() => {
    if (!token) {
      const existing = connectionRef.current
      connectionRef.current = null
      setConnection(null)
      setStatus('disconnected')
      if (existing) {
        void existing.stop()
      }
      return
    }

    const hub = createHubConnection(token)
    connectionRef.current = hub
    setConnection(hub)
    setStatus('connecting')

    hub.onreconnecting(() => setStatus('reconnecting'))
    hub.onreconnected(() => setStatus('connected'))
    hub.onclose(() => setStatus('disconnected'))

    let cancelled = false

    hub
      .start()
      .then(() => {
        if (!cancelled && hub.state === HubConnectionState.Connected) {
          setStatus('connected')
        }
      })
      .catch((err: unknown) => {
        console.error('SignalR start failed', err)
        if (!cancelled) setStatus('disconnected')
      })

    return () => {
      cancelled = true
      connectionRef.current = null
      setConnection(null)
      setStatus('disconnected')
      void hub.stop()
    }
  }, [token])

  return {
    connection,
    status,
    isConnected: status === 'connected',
  }
}
