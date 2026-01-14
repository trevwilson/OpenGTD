import { Outlet } from 'react-router'
import { PowerSyncProvider } from '@/lib/powersync'

/**
 * Root layout that provides sync context.
 * ClerkProvider is now in main.tsx, outside the router.
 */
export function RootLayout() {
  return (
    <PowerSyncProvider>
      <Outlet />
    </PowerSyncProvider>
  )
}
