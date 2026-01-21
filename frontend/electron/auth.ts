import { shell, safeStorage } from 'electron'
import { createServer, IncomingMessage, ServerResponse } from 'node:http'
import { URL } from 'node:url'
import { randomUUID } from 'node:crypto'
import Store from 'electron-store'

interface AuthStore {
  sessionToken: string | null
  userId: string | null
  expiresAt: number | null
  encryptedKey?: string // Base64 encoded encrypted key
}

interface JwtPayload {
  exp?: number
  sub?: string
}

/**
 * Get or create an encryption key for the store.
 * Uses Electron's safeStorage to encrypt the key itself,
 * storing it securely in the OS keychain.
 */
function getEncryptionKey(): string | undefined {
  // Check if safeStorage is available
  if (!safeStorage.isEncryptionAvailable()) {
    console.warn('safeStorage not available - auth data will not be encrypted')
    return undefined
  }

  // Try to get existing encrypted key from a separate config store
  const keyStore = new Store<{ encryptedKey?: string }>({
    name: 'auth-key',
  })

  const existingEncryptedKey = keyStore.get('encryptedKey')
  if (existingEncryptedKey) {
    try {
      const decrypted = safeStorage.decryptString(Buffer.from(existingEncryptedKey, 'base64'))
      return decrypted
    } catch {
      // Key corrupted, regenerate
      console.warn('Failed to decrypt auth key, regenerating')
    }
  }

  // Generate a new random key
  const newKey = randomUUID()
  const encrypted = safeStorage.encryptString(newKey)
  keyStore.set('encryptedKey', encrypted.toString('base64'))
  return newKey
}

const encryptionKey = getEncryptionKey()

const store = new Store<AuthStore>({
  name: 'auth',
  defaults: {
    sessionToken: null,
    userId: null,
    expiresAt: null,
  },
  ...(encryptionKey ? { encryptionKey } : {}),
})

// Web app URL where we have an electron-auth page that handles the flow
// This page does Clerk sign-in, gets a token, and redirects to our callback
const WEB_APP_URL = process.env.ELECTRON_AUTH_URL || 'https://opengtd.pages.dev'

function decodeJwtPayload(token: string): JwtPayload | null {
  const payloadSegment = token.split('.')[1]
  if (!payloadSegment) return null
  try {
    const json = Buffer.from(payloadSegment, 'base64url').toString('utf8')
    return JSON.parse(json) as JwtPayload
  } catch {
    return null
  }
}

/**
 * Start the OAuth flow by opening the system browser
 * Returns a promise that resolves with the session token
 */
export function startOAuthFlow(): Promise<{ token: string; userId: string | null }> {
  return new Promise((resolve, reject) => {
    // Generate a random state for CSRF protection
    const oauthState = randomUUID()

    // Create a temporary server to receive the callback
    const server = createServer((req: IncomingMessage, res: ServerResponse) => {
      const url = new URL(req.url || '/', `http://localhost`)

      if (url.pathname === '/callback') {
        const token = url.searchParams.get('token')
        const userId = url.searchParams.get('userId')
        const error = url.searchParams.get('error')
        const returnedState = url.searchParams.get('state')

        // Validate state to prevent CSRF attacks
        if (returnedState !== oauthState) {
          res.writeHead(400, { 'Content-Type': 'text/html' })
          res.end(`
            <html>
              <body style="font-family: system-ui; padding: 40px; text-align: center;">
                <h1>Authentication Error</h1>
                <p>Invalid state parameter - possible security issue.</p>
              </body>
            </html>
          `)
          server.close()
          reject(new Error('Invalid OAuth state - possible CSRF attack'))
          return
        }

        if (error) {
          res.writeHead(200, { 'Content-Type': 'text/html' })
          res.end(`
            <html>
              <body style="font-family: system-ui; padding: 40px; text-align: center;">
                <h1>Authentication Failed</h1>
                <p>${error}</p>
                <p>You can close this window.</p>
              </body>
            </html>
          `)
          server.close()
          reject(new Error(error))
          return
        }

        if (token) {
          // Store the token and extract expiry from JWT
          store.set('sessionToken', token)

          // Decode JWT to get real expiry (tokens use 'electron' template with extended expiry)
          const payload = decodeJwtPayload(token)
          const expiresAt = payload?.exp ? payload.exp * 1000 : null // Convert to ms
          const resolvedUserId = userId || payload?.sub || null
          store.set('userId', resolvedUserId)
          store.set('expiresAt', expiresAt)

          res.writeHead(200, { 'Content-Type': 'text/html' })
          res.end(`
            <html>
              <body style="font-family: system-ui; padding: 40px; text-align: center;">
                <h1>Authentication Successful!</h1>
                <p>You can close this window and return to OpenGTD.</p>
                <script>window.close()</script>
              </body>
            </html>
          `)
          server.close()
          resolve({ token, userId: resolvedUserId })
        } else {
          res.writeHead(400, { 'Content-Type': 'text/html' })
          res.end(`
            <html>
              <body style="font-family: system-ui; padding: 40px; text-align: center;">
                <h1>Authentication Error</h1>
                <p>Missing token.</p>
              </body>
            </html>
          `)
          server.close()
          reject(new Error('Missing token in callback'))
        }
        return
      }

      // For any other path, return 404
      res.writeHead(404)
      res.end('Not found')
    })

    // Listen on a random available port
    server.listen(0, '127.0.0.1', () => {
      const address = server.address()
      if (!address || typeof address === 'string') {
        reject(new Error('Failed to start callback server'))
        return
      }

      const port = address.port
      const callbackUrl = `http://127.0.0.1:${port}/callback`

      // Build the auth URL - this points to a page in our web app that handles Clerk sign-in
      // and redirects back with the token
      // Note: App uses HashRouter, so the route is in the hash fragment
      // Include state parameter for CSRF protection
      const authUrl = `${WEB_APP_URL}/#/electron-auth?callback=${encodeURIComponent(callbackUrl)}&state=${oauthState}`

      console.log(`Opening auth URL: ${authUrl}`)
      console.log(`Callback server listening on port ${port}`)

      // Open in system browser
      shell.openExternal(authUrl)

      // Timeout after 5 minutes
      setTimeout(() => {
        server.close()
        reject(new Error('Authentication timed out'))
      }, 5 * 60 * 1000)
    })

    server.on('error', (err) => {
      reject(err)
    })
  })
}

/**
 * Get the stored session token if not expired.
 */
export function getStoredToken(): string | null {
  const token = store.get('sessionToken')
  if (!token) return null

  const expiresAt = store.get('expiresAt')
  if (expiresAt && Date.now() > expiresAt) {
    // Token expired, clear it
    clearStoredToken()
    return null
  }

  return token
}

/**
 * Get the stored user ID
 */
export function getStoredUserId(): string | null {
  return store.get('userId')
}

/**
 * Clear the stored authentication
 */
export function clearStoredToken(): void {
  store.delete('sessionToken')
  store.delete('userId')
  store.delete('expiresAt')
}

/**
 * Check if we have a valid stored session
 */
export function isAuthenticated(): boolean {
  return getStoredToken() !== null
}
