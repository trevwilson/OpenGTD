import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { RouterProvider } from 'react-router'
import { ClerkProvider } from '@clerk/clerk-react'
import { router } from './router'
import { isElectron } from './lib/electron'
import './styles/index.css'

const CLERK_PUBLISHABLE_KEY = import.meta.env.VITE_CLERK_PUBLISHABLE_KEY
const SKIP_AUTH = import.meta.env.VITE_SKIP_AUTH === 'true'

function Root() {
  // In skip-auth mode or Electron, bypass ClerkProvider entirely
  // Electron uses its own OAuth flow with stored tokens
  if (SKIP_AUTH || isElectron()) {
    return <RouterProvider router={router} />
  }

  if (!CLERK_PUBLISHABLE_KEY) {
    throw new Error('Missing VITE_CLERK_PUBLISHABLE_KEY environment variable')
  }

  return (
    <ClerkProvider publishableKey={CLERK_PUBLISHABLE_KEY}>
      <RouterProvider router={router} />
    </ClerkProvider>
  )
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <Root />
  </StrictMode>,
)
