import { Outlet } from 'react-router-dom'
import { ClerkProvider } from '@clerk/clerk-react'
import { AuthGate } from './auth/AuthGate'
import { PowerSyncProvider } from '@/lib/powersync'

const CLERK_PUBLISHABLE_KEY = import.meta.env.VITE_CLERK_PUBLISHABLE_KEY
const SKIP_AUTH = import.meta.env.VITE_SKIP_AUTH === 'true'

/**
 * Root layout that provides authentication and sync context.
 * Must be inside RouterProvider for @clerk/react-router to work correctly.
 */
export function RootLayout() {
  // In skip-auth mode, bypass Clerk entirely
  if (SKIP_AUTH) {
    return (
      <PowerSyncProvider>
        <Outlet />
      </PowerSyncProvider>
    )
  }

  if (!CLERK_PUBLISHABLE_KEY) {
    throw new Error('Missing VITE_CLERK_PUBLISHABLE_KEY environment variable')
  }

  return (
    <ClerkProvider 
      publishableKey={CLERK_PUBLISHABLE_KEY}
      // routerPush={(to:string) => {
      //   let redirectUrl = to.replace("/#/?redirect_url=", "");

      // }}
      // routerReplace={(to:string) => {
      //   window.location.hash
      // }}
      // routerReplace={(to :string) => {
      //   const newHash = to.startsWith('#') ? to : '#' + to
      //   window.location.replace(window.location.origin + window.location.pathname + newHash)
      // }}
    >
      <AuthGate>
        <PowerSyncProvider>
          <Outlet />
        </PowerSyncProvider>
      </AuthGate>
    </ClerkProvider>
  )
}
