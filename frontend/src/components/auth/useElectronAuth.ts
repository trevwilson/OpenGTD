import { createContext, useContext } from 'react'

/** Context for Electron auth actions (sign out, etc.) */
export interface ElectronAuthContextType {
  signOut: () => Promise<void>
}

export const ElectronAuthContext = createContext<ElectronAuthContextType | null>(null)

/** Hook to access Electron auth actions. Returns null in non-Electron environments. */
export function useElectronAuth() {
  return useContext(ElectronAuthContext)
}
