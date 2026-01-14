import { SignedIn, SignedOut, SignIn, useAuth } from '@clerk/clerk-react'
import type { ReactNode } from 'react'

const SKIP_AUTH = import.meta.env.VITE_SKIP_AUTH === 'true'

interface AuthGateProps {
  children: ReactNode
}

/**
 * Gates access to the app behind authentication.
 * Shows Clerk's SignIn component if not authenticated.
 * In local dev mode (VITE_SKIP_AUTH=true), always shows children.
 */
export function AuthGate({ children }: AuthGateProps) {
  if (SKIP_AUTH) {
    return <>{children}</>
  }

  return <AuthGateInner>{children}</AuthGateInner>
}

function AuthGateInner({ children }: AuthGateProps) {
  const { isLoaded } = useAuth()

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

  return (
    <>
      <SignedIn>{children}</SignedIn>
      <SignedOut>
        <div className="flex items-center justify-center min-h-screen bg-gray-50">
          <SignIn forceRedirectUrl="/"/>
        </div>
      </SignedOut>
    </>
  )
}
