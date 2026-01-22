import { createContext, useContext } from 'react'

/** Context for sign-out functionality across all auth modes */
export interface SignOutContextType {
  signOut: () => Promise<void>
  isSigningOut: boolean
}

export const SignOutContext = createContext<SignOutContextType | null>(null)

/**
 * Hook to access sign-out functionality.
 * Works across all auth modes (Clerk web, Electron, skip-auth).
 * Must be used within a ProtectedLayout.
 */
export function useSignOut(): SignOutContextType {
  const context = useContext(SignOutContext)
  if (!context) {
    throw new Error('useSignOut must be used within ProtectedLayout')
  }
  return context
}
