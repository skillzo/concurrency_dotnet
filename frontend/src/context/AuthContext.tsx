import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react'
import * as authApi from '../api/auth'
import {
  clearAuthStorage,
  getStoredUser,
  getToken,
  setStoredUser,
  setToken,
} from '../lib/tokenStorage'
import type { StoredUser } from '../types'

interface AuthContextValue {
  user: StoredUser | null
  token: string | null
  isAuthenticated: boolean
  isLoading: boolean
  login: (email: string, password: string) => Promise<string | null>
  register: (
    username: string,
    email: string,
    password: string,
  ) => Promise<string | null>
  logout: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

function persistAuth(token: string, userId: string, username: string) {
  setToken(token)
  setStoredUser({ userId, username })
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<StoredUser | null>(() => getStoredUser())
  const [token, setTokenState] = useState<string | null>(() => getToken())
  const [isLoading, setIsLoading] = useState(true)

  useEffect(() => {
    const storedToken = getToken()
    if (!storedToken) {
      setIsLoading(false)
      return
    }

    authApi
      .me(storedToken)
      .then((res) => {
        if (res.success && res.data) {
          const nextUser = {
            userId: res.data.userId,
            username: res.data.username,
          }
          setUser(nextUser)
          setTokenState(storedToken)
          setStoredUser(nextUser)
        } else {
          clearAuthStorage()
          setUser(null)
          setTokenState(null)
        }
      })
      .catch(() => {
        clearAuthStorage()
        setUser(null)
        setTokenState(null)
      })
      .finally(() => setIsLoading(false))
  }, [])

  const login = useCallback(async (email: string, password: string) => {
    const res = await authApi.login(email, password)
    if (!res.success || !res.data) return res.message

    persistAuth(res.data.token, res.data.userId, res.data.username)
    setTokenState(res.data.token)
    setUser({ userId: res.data.userId, username: res.data.username })
    return null
  }, [])

  const register = useCallback(
    async (username: string, email: string, password: string) => {
      const res = await authApi.register(username, email, password)
      if (!res.success || !res.data) return res.message

      persistAuth(res.data.token, res.data.userId, res.data.username)
      setTokenState(res.data.token)
      setUser({ userId: res.data.userId, username: res.data.username })
      return null
    },
    [],
  )

  const logout = useCallback(() => {
    clearAuthStorage()
    setUser(null)
    setTokenState(null)
  }, [])

  const value = useMemo(
    () => ({
      user,
      token,
      isAuthenticated: !!token && !!user,
      isLoading,
      login,
      register,
      logout,
    }),
    [user, token, isLoading, login, register, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used within AuthProvider')
  return ctx
}
