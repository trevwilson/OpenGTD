import { useCallback, useEffect, useState } from 'react'
import { Navigate, Outlet, useLocation } from 'react-router'
import { useAuth } from '@clerk/clerk-react'
import { isElectron, isElectronAuthenticated, startElectronOAuth, electronSignOut } from '@/lib/electron'
import { closePowerSync, PowerSyncProvider } from '@/lib/powersync'
import { storeRedirectDestination } from './authUtils'
import { ElectronAuthContext } from './useElectronAuth'
import { SignOutContext } from './useSignOut'

const SKIP_AUTH = import.meta.env.VITE_SKIP_AUTH === 'true'

/**
 * Layout wrapper that requires authentication.
 * Redirects to /sign-in if not authenticated, storing the intended destination.
 */
export function ProtectedLayout() {
  // In skip-auth mode, bypass Clerk entirely (no ClerkProvider exists)
  if (SKIP_AUTH) {
    return <SkipAuthProtectedLayout />
  }

  // In Electron, use custom OAuth flow instead of Clerk
  if (isElectron()) {
    return <ElectronProtectedLayout />
  }

  return <ClerkProtectedLayout />
}

/** Skip-auth mode layout - no real auth, but provides sign-out to clear local data */
function SkipAuthProtectedLayout() {
  const [isSigningOut, setIsSigningOut] = useState(false)

  async function handleSignOut() {
    setIsSigningOut(true)
    try {
      // Best-effort cleanup - don't block sign-out if this fails
      try {
        await closePowerSync()
      } catch (err) {
        console.error('Failed to close PowerSync during sign-out', err)
      }
      sessionStorage.clear()
      // Reload to reset app state
      window.location.reload()
    } finally {
      setIsSigningOut(false)
    }
  }

  return (
    <SignOutContext.Provider value={{ signOut: handleSignOut, isSigningOut }}>
      <PowerSyncProvider>
        <Outlet />
      </PowerSyncProvider>
    </SignOutContext.Provider>
  )
}

/** Electron-specific auth layout using stored OAuth token */
function ElectronProtectedLayout() {
  const [isLoading, setIsLoading] = useState(true)
  const [isAuthenticated, setIsAuthenticated] = useState(false)
  const [isSigningIn, setIsSigningIn] = useState(false)
  const [isSigningOut, setIsSigningOut] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const checkAuth = useCallback(async () => {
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
  }, [])

  useEffect(() => {
    void checkAuth()
  }, [checkAuth])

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
    setIsSigningOut(true)
    try {
      // Best-effort cleanup - don't block sign-out if this fails
      try {
        await closePowerSync()
      } catch (err) {
        console.error('Failed to close PowerSync during sign-out', err)
      }
      sessionStorage.clear()
      // Then sign out from Electron (clears stored token)
      await electronSignOut()
      setIsAuthenticated(false)
    } finally {
      setIsSigningOut(false)
    }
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

  // Authenticated - provide sign out handler via context
  return (
    <SignOutContext.Provider value={{ signOut: handleSignOut, isSigningOut }}>
      <ElectronAuthContext.Provider value={{ signOut: handleSignOut }}>
        <PowerSyncProvider>
          <Outlet />
        </PowerSyncProvider>
      </ElectronAuthContext.Provider>
    </SignOutContext.Provider>
  )
}

/** Inner component that uses Clerk hooks - only rendered when ClerkProvider exists */
function ClerkProtectedLayout() {
  const { isLoaded, isSignedIn, signOut: clerkSignOut } = useAuth()
  const location = useLocation()
  const [isSigningOut, setIsSigningOut] = useState(false)

  async function handleSignOut() {
    setIsSigningOut(true)
    try {
      // Best-effort cleanup - don't block sign-out if this fails
      try {
        await closePowerSync()
      } catch (err) {
        console.error('Failed to close PowerSync during sign-out', err)
      }
      sessionStorage.clear()
      // Then sign out from Clerk (triggers redirect via isSignedIn check)
      await clerkSignOut()
    } finally {
      setIsSigningOut(false)
    }
  }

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
    <SignOutContext.Provider value={{ signOut: handleSignOut, isSigningOut }}>
      <PowerSyncProvider>
        <Outlet />
      </PowerSyncProvider>
    </SignOutContext.Provider>
  )
}
