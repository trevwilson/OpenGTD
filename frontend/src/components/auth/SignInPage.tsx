import { useState, useRef } from 'react'
import { Navigate, useNavigate } from 'react-router'
import { useSignIn, useSignUp, useAuth } from '@clerk/clerk-react'
import { isElectron } from '@/lib/electron'
import { getAndClearRedirectDestination } from './authUtils'

type Mode = 'sign-in' | 'sign-up'

/** Extract error message from Clerk error response */
function getClerkErrorMessage(err: unknown, defaultMessage: string): string {
  const clerkError = err as { errors?: Array<{ message?: string; code?: string }> }
  const firstError = clerkError.errors?.[0]
  if (firstError?.code === 'form_identifier_not_found') {
    return 'No account found with this email. Please sign up.'
  }
  return firstError?.message || defaultMessage
}

/**
 * Custom auth page using Clerk's headless hooks.
 * Supports both sign-in and sign-up with email/password.
 * Avoids the SignIn/SignUp components which have URL manipulation issues with HashRouter.
 */
export function SignInPage() {
  // In Electron, this page should not be accessible - Electron uses its own OAuth flow
  // Return a fallback to prevent Clerk hooks from running without ClerkProvider
  if (isElectron()) {
    return (
      <div className="theme-ink-refined ir-fullscreen-message">
        <div className="ir-fullscreen-content">
          <h1>Not Available</h1>
          <p className="ir-fullscreen-text">Please use the app&apos;s sign-in button.</p>
        </div>
      </div>
    )
  }

  const { isLoaded: authLoaded, isSignedIn } = useAuth()
  const { isLoaded: signInLoaded, signIn, setActive: setSignInActive } = useSignIn()
  const { isLoaded: signUpLoaded, signUp, setActive: setSignUpActive } = useSignUp()
  const navigate = useNavigate()

  const [mode, setMode] = useState<Mode>('sign-in')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  // Store redirect destination once on first render to avoid race conditions.
  // After successful sign-in, Clerk's isSignedIn updates which triggers a re-render.
  // Without this ref, getAndClearRedirectDestination() could be called twice
  // (once in form handler, once in the isSignedIn check), losing the destination.
  const redirectDestinationRef = useRef<string | undefined>(undefined)
  if (redirectDestinationRef.current === undefined) {
    redirectDestinationRef.current = getAndClearRedirectDestination()
  }
  const redirectDestination = redirectDestinationRef.current

  // Still loading Clerk
  if (!authLoaded || !signInLoaded || !signUpLoaded) {
    return (
      <div className="theme-ink-refined ir-fullscreen-message">
        <div className="ir-fullscreen-content">
          <div className="ir-spinner ir-spinner-lg" style={{ margin: '0 auto 1rem' }} />
          <p className="ir-fullscreen-text">Loading...</p>
        </div>
      </div>
    )
  }

  // Already signed in, redirect to stored destination
  if (isSignedIn) {
    return <Navigate to={redirectDestination} replace />
  }

  const handleSignIn = async (e: React.FormEvent) => {
    e.preventDefault()
    setError('')
    setLoading(true)

    try {
      const result = await signIn.create({
        identifier: email,
        password,
      })

      if (result.status === 'complete') {
        await setSignInActive({ session: result.createdSessionId })
        void navigate(redirectDestination, { replace: true })
      } else {
        // Handle other statuses (MFA, etc.)
        console.error('Unexpected sign-in status:', result.status)
        setError('Sign-in incomplete. Please try again.')
      }
    } catch (err: unknown) {
      console.error('Sign-in error:', err)
      setError(getClerkErrorMessage(err, 'Sign-in failed. Please try again.'))
    } finally {
      setLoading(false)
    }
  }

  const handleSignUp = async (e: React.FormEvent) => {
    e.preventDefault()
    setError('')
    setLoading(true)

    try {
      const result = await signUp.create({
        emailAddress: email,
        password,
      })

      if (result.status === 'complete') {
        await setSignUpActive({ session: result.createdSessionId })
        void navigate(redirectDestination, { replace: true })
      } else if (result.status === 'missing_requirements') {
        // Note: email verification is not supported in this flow; ensure it is disabled in Clerk.
        if (result.unverifiedFields.includes('email_address')) {
          await signUp.prepareEmailAddressVerification({ strategy: 'email_code' })
          setError('Please check your email for a verification code. (Email verification not yet implemented in this form)')
        } else {
          console.error('Missing requirements:', result)
          setError('Sign-up incomplete. Please try again.')
        }
      } else {
        console.error('Unexpected sign-up status:', result.status)
        setError('Sign-up incomplete. Please try again.')
      }
    } catch (err: unknown) {
      console.error('Sign-up error:', err)
      setError(getClerkErrorMessage(err, 'Sign-up failed. Please try again.'))
    } finally {
      setLoading(false)
    }
  }

  const switchMode = () => {
    setMode(mode === 'sign-in' ? 'sign-up' : 'sign-in')
    setError('')
    setPassword('')
  }

  return (
    <div className="theme-ink-refined ir-auth-page">
      <div className="ir-auth-container">
        {/* Brand mark */}
        <div className="ir-auth-brand">
          <div className="ir-auth-logo">GTD</div>
          <span className="ir-auth-brand-name">OpenGTD</span>
        </div>

        {/* Auth card */}
        <div className="ir-auth-card">
          <div className="ir-auth-card-header">
            <h1 className="ir-auth-title">
              {mode === 'sign-in' ? 'Welcome back' : 'Create account'}
            </h1>
            <p className="ir-auth-subtitle">
              {mode === 'sign-in'
                ? 'Sign in to continue to your tasks'
                : 'Start organizing your life'}
            </p>
          </div>

          {error && (
            <div className="ir-alert ir-alert-danger" style={{ marginBottom: '1.25rem' }}>
              <div className="ir-alert-content">
                <p className="ir-alert-message">{error}</p>
              </div>
            </div>
          )}

          <form onSubmit={mode === 'sign-in' ? handleSignIn : handleSignUp}>
            <div className="ir-form-group">
              <label htmlFor="email" className="ir-label">
                Email address
              </label>
              <input
                id="email"
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="you@example.com"
                required
                autoFocus
                disabled={loading}
                className="ir-input"
              />
            </div>

            <div className="ir-form-group">
              <label htmlFor="password" className="ir-label">
                Password
              </label>
              <input
                id="password"
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder={mode === 'sign-up' ? 'Create a password' : 'Enter your password'}
                required
                disabled={loading}
                className="ir-input"
              />
            </div>

            <button
              type="submit"
              disabled={loading || !email || !password}
              className="ir-btn ir-btn-primary ir-auth-submit"
            >
              {loading ? (
                <>
                  <span className="ir-spinner ir-spinner-sm" />
                  {mode === 'sign-in' ? 'Signing in...' : 'Creating account...'}
                </>
              ) : (
                mode === 'sign-in' ? 'Sign in' : 'Create account'
              )}
            </button>
          </form>

          <div className="ir-auth-switch">
            <span>
              {mode === 'sign-in' ? "Don't have an account?" : 'Already have an account?'}
            </span>
            <button
              type="button"
              onClick={switchMode}
              disabled={loading}
              className="ir-auth-switch-link"
            >
              {mode === 'sign-in' ? 'Sign up' : 'Sign in'}
            </button>
          </div>
        </div>

        {/* Footer */}
        <div className="ir-auth-footer">
          <p>Capture everything. Process with intention.</p>
        </div>
      </div>
    </div>
  )
}
