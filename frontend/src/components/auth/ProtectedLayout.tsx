import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from '@clerk/clerk-react'
import { createContext, useContext, useEffect, useState } from 'react'
import { PowerSyncProvider } from '@/lib/powersync'
import { isElectron, isElectronAuthenticated, startElectronOAuth, electronSignOut } from '@/lib/electron'
import { storeRedirectDestination } from './authUtils'

const SKIP_AUTH = import.meta.env.VITE_SKIP_AUTH === 'true'

// Context for Electron auth actions (sign out, etc.)
interface ElectronAuthContextType {
  signOut: () => Promise<void>
}

const ElectronAuthContext = createContext<ElectronAuthContextType | null>(null)

export function useElectronAuth() {
  return useContext(ElectronAuthContext)
}

/**
 * Layout wrapper that requires authentication.
 * Redirects to /sign-in if not authenticated, storing the intended destination.
 */
export function ProtectedLayout() {
  // In skip-auth mode, bypass Clerk entirely (no ClerkProvider exists)
  if (SKIP_AUTH) {
    return (
      <PowerSyncProvider>
        <Outlet />
      </PowerSyncProvider>
    )
  }

  // In Electron, use custom OAuth flow instead of Clerk
  if (isElectron()) {
    return <ElectronProtectedLayout />
  }

  return <ClerkProtectedLayout />
}

/** Electron-specific auth layout using stored OAuth token */
function ElectronProtectedLayout() {
  const [isLoading, setIsLoading] = useState(true)
  const [isAuthenticated, setIsAuthenticated] = useState(false)
  const [isSigningIn, setIsSigningIn] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    checkAuth()
  }, [])

  async function checkAuth() {
    setIsLoading(true)
    try {
      const authenticated = await isElectronAuthenticated()
      setIsAuthenticated(authenticated)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to check authentication')
      setIsAuthenticated(false)
    } finally {
      setIsLoading(false)
    }
  }

  async function handleSignIn() {
    setIsSigningIn(true)
    setError(null)
    try {
      const result = await startElectronOAuth()
      if (result?.success) {
        setIsAuthenticated(true)
      } else {
        setError(result?.error || 'Sign in failed')
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Sign in failed')
    } finally {
      setIsSigningIn(false)
    }
  }

  async function handleSignOut() {
    await electronSignOut()
    setIsAuthenticated(false)
  }

  if (isLoading) {
    return (
      <div className="theme-ink-refined ir-fullscreen-message">
        <div className="ir-fullscreen-content">
          <div className="ir-spinner ir-spinner-lg" style={{ margin: '0 auto 1rem' }} />
          <p className="ir-fullscreen-text">Loading...</p>
        </div>
      </div>
    )
  }

  if (!isAuthenticated) {
    return (
      <div className="theme-ink-refined ir-fullscreen-message">
        <div className="ir-fullscreen-content">
          <h1 style={{ marginBottom: '1rem' }}>Sign In to OpenGTD</h1>
          <p style={{ marginBottom: '1.5rem', color: 'var(--ir-text-secondary)' }}>
            Sign in with your account to sync your tasks across devices.
          </p>
          {error && (
            <p style={{ marginBottom: '1rem', color: 'var(--ir-status-error)' }}>{error}</p>
          )}
          <button
            onClick={handleSignIn}
            disabled={isSigningIn}
            className="ir-button ir-button-primary"
            style={{ padding: '0.75rem 2rem' }}
          >
            {isSigningIn ? 'Opening browser...' : 'Sign In with Browser'}
          </button>
        </div>
      </div>
    )
  }

  // Authenticated - provide sign out handler via context or props if needed
  return (
    <ElectronAuthContext.Provider value={{ signOut: handleSignOut }}>
      <PowerSyncProvider>
        <Outlet />
      </PowerSyncProvider>
    </ElectronAuthContext.Provider>
  )
}

/** Inner component that uses Clerk hooks - only rendered when ClerkProvider exists */
function ClerkProtectedLayout() {
  const { isLoaded, isSignedIn } = useAuth()
  const location = useLocation()

  // Still loading Clerk
  if (!isLoaded) {
    return (
      <div className="theme-ink-refined ir-fullscreen-message">
        <div className="ir-fullscreen-content">
          <div className="ir-spinner ir-spinner-lg" style={{ margin: '0 auto 1rem' }} />
          <p className="ir-fullscreen-text">Loading...</p>
        </div>
      </div>
    )
  }

  // Not signed in, store destination and redirect to sign-in
  if (!isSignedIn) {
    storeRedirectDestination(location.pathname + location.search)
    return <Navigate to="/sign-in" replace />
  }

  return (
    <PowerSyncProvider>
      <Outlet />
    </PowerSyncProvider>
  )
}
