import { useAuth, useUser } from '@clerk/clerk-react'
import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router'
import { storeRedirectDestination } from './authUtils'

/**
 * Special page for Electron OAuth flow.
 *
 * Flow:
 * 1. Electron opens this page with ?callback=http://127.0.0.1:PORT/callback
 * 2. If not signed in, user signs in with Clerk
 * 3. After sign-in, we get a session token and redirect to the callback URL
 */
export function ElectronAuthPage() {
  const { isSignedIn, isLoaded, getToken } = useAuth()
  const { user } = useUser()
  const [searchParams] = useSearchParams()
  const [status, setStatus] = useState<'loading' | 'signing-in' | 'getting-token' | 'redirecting' | 'error'>('loading')
  const [error, setError] = useState<string | null>(null)

  const callbackUrl = searchParams.get('callback')

  useEffect(() => {
    if (!isLoaded) return

    async function handleAuth() {
      // Validate callback URL
      if (!callbackUrl) {
        setStatus('error')
        setError('Missing callback URL parameter')
        return
      }

      // Validate it's a localhost URL for security
      try {
        const url = new URL(callbackUrl)
        if (url.hostname !== '127.0.0.1' && url.hostname !== 'localhost') {
          setStatus('error')
          setError('Invalid callback URL - must be localhost')
          return
        }
      } catch {
        setStatus('error')
        setError('Invalid callback URL format')
        return
      }

      if (!isSignedIn) {
        // Not signed in - show sign-in UI
        setStatus('signing-in')
        return
      }

      // Signed in - get token and redirect
      setStatus('getting-token')

      try {
        // Get a long-lived token using the 'electron' JWT template
        // This template is configured in Clerk dashboard with extended expiry (7 days)
        const token = await getToken({ template: 'electron' })

        if (!token) {
          setStatus('error')
          setError('Failed to get session token')
          return
        }

        // Redirect to callback with token
        setStatus('redirecting')
        const redirectUrl = new URL(callbackUrl)
        redirectUrl.searchParams.set('token', token)
        redirectUrl.searchParams.set('userId', user?.id || '')

        window.location.href = redirectUrl.toString()
      } catch (err) {
        setStatus('error')
        setError(`Failed to get token: ${err instanceof Error ? err.message : 'Unknown error'}`)
      }
    }

    handleAuth()
  }, [isLoaded, isSignedIn, callbackUrl, getToken, user?.id])

  // Handle sign-in redirect
  useEffect(() => {
    if (status === 'signing-in' && callbackUrl) {
      const redirectTarget = `/electron-auth?callback=${encodeURIComponent(callbackUrl)}`
      storeRedirectDestination(redirectTarget)
      // Redirect to sign-in page
      window.location.hash = '/sign-in'
    }
  }, [status, callbackUrl])

  if (status === 'error') {
    return (
      <div style={{ padding: '40px', textAlign: 'center', fontFamily: 'system-ui' }}>
        <h1>Authentication Error</h1>
        <p style={{ color: 'red' }}>{error}</p>
        <p>Please close this window and try again from the OpenGTD app.</p>
      </div>
    )
  }

  if (status === 'loading' || status === 'getting-token') {
    return (
      <div style={{ padding: '40px', textAlign: 'center', fontFamily: 'system-ui' }}>
        <h1>Authenticating...</h1>
        <p>Please wait while we set up your session.</p>
      </div>
    )
  }

  if (status === 'redirecting') {
    return (
      <div style={{ padding: '40px', textAlign: 'center', fontFamily: 'system-ui' }}>
        <h1>Success!</h1>
        <p>Redirecting back to OpenGTD...</p>
      </div>
    )
  }

  if (status === 'signing-in') {
    return (
      <div style={{ padding: '40px', textAlign: 'center', fontFamily: 'system-ui' }}>
        <h1>Sign In Required</h1>
        <p>Redirecting to sign-in...</p>
      </div>
    )
  }

  return null
}
