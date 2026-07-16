import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr'

export function createHubConnection(token: string): HubConnection {
  const baseUrl = import.meta.env.VITE_API_URL as string
  const url = `${baseUrl}/hubs/chat?access_token=${encodeURIComponent(token)}`

  return new HubConnectionBuilder()
    .withUrl(url, { withCredentials: true })
    .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
    .configureLogging(LogLevel.Information)
    .build()
}

export function isHubConnected(connection: HubConnection | null): boolean {
  return connection?.state === HubConnectionState.Connected
}
