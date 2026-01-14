import { useAuth } from '@clerk/clerk-react'
import { Navigate, Outlet, useLocation } from 'react-router'

const SKIP_AUTH = import.meta.env.VITE_SKIP_AUTH === 'true'
const REDIRECT_KEY = 'auth_redirect_to'

/**
 * Layout wrapper that requires authentication.
 * Redirects to /sign-in if not authenticated, storing the intended destination.
 */
export function ProtectedLayout() {
  const { isLoaded, isSignedIn } = useAuth()
  const location = useLocation()

  // In skip-auth mode, always render children
  if (SKIP_AUTH) {
    return <Outlet />
  }

  // Still loading Clerk
  if (!isLoaded) {
    return (
      <div className="flex items-center justify-center min-h-screen">
        <div className="text-center">
          <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-gray-900 mx-auto" />
          <p className="mt-2 text-gray-600">Loading...</p>
        </div>
      </div>
    )
  }

  // Not signed in, store destination and redirect to sign-in
  if (!isSignedIn) {
    const destination = location.pathname + location.search
    if (destination !== '/') {
      sessionStorage.setItem(REDIRECT_KEY, destination)
    }
    return <Navigate to="/sign-in" replace />
  }

  return <Outlet />
}

/** Get and clear the stored redirect destination */
export function getAndClearRedirectDestination(): string {
  const destination = sessionStorage.getItem(REDIRECT_KEY) || '/'
  sessionStorage.removeItem(REDIRECT_KEY)
  return destination
}
