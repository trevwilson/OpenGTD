import { useState } from 'react'
import { useSignIn, useSignUp, useAuth } from '@clerk/clerk-react'
import { Navigate, useNavigate } from 'react-router'
import { getAndClearRedirectDestination } from './ProtectedLayout'

type Mode = 'sign-in' | 'sign-up'

/**
 * Custom auth page using Clerk's headless hooks.
 * Supports both sign-in and sign-up with email/password.
 * Avoids the SignIn/SignUp components which have URL manipulation issues with HashRouter.
 */
export function SignInPage() {
  const { isLoaded: authLoaded, isSignedIn } = useAuth()
  const { isLoaded: signInLoaded, signIn, setActive: setSignInActive } = useSignIn()
  const { isLoaded: signUpLoaded, signUp, setActive: setSignUpActive } = useSignUp()
  const navigate = useNavigate()

  const [mode, setMode] = useState<Mode>('sign-in')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  // Still loading Clerk
  if (!authLoaded || !signInLoaded || !signUpLoaded) {
    return (
      <div className="flex items-center justify-center min-h-screen">
        <div className="text-center">
          <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-gray-900 mx-auto" />
          <p className="mt-2 text-gray-600">Loading...</p>
        </div>
      </div>
    )
  }

  // Already signed in, redirect to stored destination
  if (isSignedIn) {
    const destination = getAndClearRedirectDestination()
    return <Navigate to={destination} replace />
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
        const destination = getAndClearRedirectDestination()
        navigate(destination, { replace: true })
      } else {
        // Handle other statuses (MFA, etc.)
        console.error('Unexpected sign-in status:', result.status)
        setError('Sign-in incomplete. Please try again.')
      }
    } catch (err: any) {
      console.error('Sign-in error:', err)
      const message = err.errors?.[0]?.message || 'Sign-in failed. Please try again.'

      // If account doesn't exist, suggest sign-up
      if (err.errors?.[0]?.code === 'form_identifier_not_found') {
        setError('No account found with this email. Please sign up.')
      } else {
        setError(message)
      }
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
        const destination = getAndClearRedirectDestination()
        navigate(destination, { replace: true })
      } else if (result.status === 'missing_requirements') {
        // Email verification might be required
        // For now, check if we need to verify email
        if (result.unverifiedFields?.includes('email_address')) {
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
    } catch (err: any) {
      console.error('Sign-up error:', err)
      const message = err.errors?.[0]?.message || 'Sign-up failed. Please try again.'
      setError(message)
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
    <div className="flex items-center justify-center min-h-screen bg-gray-50">
      <div className="w-full max-w-md p-8 bg-white rounded-lg shadow-md">
        <h1 className="text-2xl font-semibold text-center text-gray-900 mb-6">
          {mode === 'sign-in' ? 'Sign in to OpenGTD' : 'Create your account'}
        </h1>

        {error && (
          <div className="mb-4 p-3 bg-red-50 border border-red-200 rounded-md">
            <p className="text-sm text-red-600">{error}</p>
          </div>
        )}

        <form onSubmit={mode === 'sign-in' ? handleSignIn : handleSignUp}>
          <div className="mb-4">
            <label htmlFor="email" className="block text-sm font-medium text-gray-700 mb-1">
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
              className="w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm
                       focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-blue-500
                       disabled:bg-gray-100 disabled:cursor-not-allowed"
            />
          </div>

          <div className="mb-6">
            <label htmlFor="password" className="block text-sm font-medium text-gray-700 mb-1">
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
              className="w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm
                       focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-blue-500
                       disabled:bg-gray-100 disabled:cursor-not-allowed"
            />
          </div>

          <button
            type="submit"
            disabled={loading || !email || !password}
            className="w-full py-2 px-4 bg-blue-600 text-white font-medium rounded-md
                     hover:bg-blue-700 focus:outline-none focus:ring-2 focus:ring-blue-500
                     disabled:bg-blue-400 disabled:cursor-not-allowed"
          >
            {loading
              ? (mode === 'sign-in' ? 'Signing in...' : 'Creating account...')
              : (mode === 'sign-in' ? 'Sign in' : 'Create account')}
          </button>
        </form>

        <div className="mt-4 text-center text-sm">
          <span className="text-gray-600">
            {mode === 'sign-in' ? "Don't have an account? " : 'Already have an account? '}
          </span>
          <button
            type="button"
            onClick={switchMode}
            disabled={loading}
            className="text-blue-600 hover:text-blue-800 font-medium disabled:cursor-not-allowed"
          >
            {mode === 'sign-in' ? 'Sign up' : 'Sign in'}
          </button>
        </div>
      </div>
    </div>
  )
}
