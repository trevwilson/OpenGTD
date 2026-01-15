import { useAuth } from '@clerk/clerk-react'
import { Navigate, Outlet, useLocation } from 'react-router'
import { PowerSyncProvider } from '@/lib/powersync'
import { storeRedirectDestination } from './authUtils'

const SKIP_AUTH = import.meta.env.VITE_SKIP_AUTH === 'true'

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

  return <ClerkProtectedLayout />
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
