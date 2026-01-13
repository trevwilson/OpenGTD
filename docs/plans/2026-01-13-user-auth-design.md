# User Authentication Design (Clerk + PowerSync)

## Summary

Replace shared API key authentication with per-user authentication using Clerk. Backend validates Clerk tokens and issues PowerSync JWTs. Designed for single-user now with multi-user expansion later.

## Architecture

```
┌─────────┐      ┌─────────┐      ┌─────────┐      ┌──────────────┐
│  User   │─────▶│  Clerk  │─────▶│ Backend │─────▶│ PowerSync    │
│         │      │ (login) │      │ (token) │      │ Cloud        │
└─────────┘      └─────────┘      └─────────┘      └──────────────┘
```

**Flow:**
1. User logs in via Clerk embedded component (`<SignIn />`)
2. Frontend receives Clerk session JWT
3. Frontend calls `POST /api/auth/powersync-token` with Clerk JWT in `Authorization: Bearer` header
4. Backend validates Clerk JWT using Clerk's JWKS (cached)
5. Backend issues PowerSync HS256 JWT with `sub: <clerk_user_id>` and `user_id` claim
6. Frontend uses PowerSync JWT for sync (24h expiration)

**Local development:** Set `VITE_SKIP_AUTH=true` to bypass Clerk and use a hardcoded dev user.

## Backend Changes

### New Endpoint: `POST /api/auth/powersync-token`

**Request:**
```
Authorization: Bearer <clerk_jwt>
```

**Response (200):**
```json
{ "token": "<powersync_jwt>" }
```

**Error responses:**
- 401: Missing/invalid/expired Clerk JWT
- 500: Server configuration error

**Implementation notes:**
- Validate Clerk JWT using JWKS from `https://<clerk-domain>/.well-known/jwks.json`
- Cache JWKS with 1-hour TTL to reduce validation overhead
- Extract Clerk user ID from `sub` claim
- Issue PowerSync JWT with:
  - `sub`: Clerk user ID
  - `user_id`: Clerk user ID (for sync rules)
  - `aud`: PowerSync instance URL
  - `exp`: 24 hours from now

### Modify: `ApiKeyAuthenticationMiddleware`

Update to support both API key and Clerk JWT authentication:

```csharp
// Auth method priority:
// 1. API key (X-API-Key header) - for scripts/admin tools
// 2. Clerk JWT (Authorization: Bearer) - for user requests
// 3. Dev bypass (if SKIP_AUTH=true in development)

if (TryApiKeyAuth(context, out var apiKeyResult)) {
    // API key valid, continue
} else if (TryClerkJwtAuth(context, out var clerkResult)) {
    context.Items["UserId"] = clerkResult.UserId;
} else if (IsDevBypass()) {
    context.Items["UserId"] = "dev-user";
} else {
    return Unauthorized();
}
```

### New Service: `IClerkAuthService`

```csharp
public interface IClerkAuthService
{
    Task<ClerkValidationResult> ValidateTokenAsync(string token);
    Task<string> GeneratePowerSyncTokenAsync(string clerkUserId);
}
```

Responsibilities:
- Fetch and cache Clerk JWKS
- Validate Clerk JWT signatures and claims
- Generate PowerSync JWTs with user claims

## Frontend Changes

### New Dependencies

```bash
npm install @clerk/clerk-react
```

### Provider Setup (main.tsx)

```tsx
import { ClerkProvider } from '@clerk/clerk-react'

const clerkPubKey = import.meta.env.VITE_CLERK_PUBLISHABLE_KEY

// Skip auth in local dev mode
const skipAuth = import.meta.env.VITE_SKIP_AUTH === 'true'

function App() {
  if (skipAuth) {
    return <AppContent />
  }

  return (
    <ClerkProvider publishableKey={clerkPubKey}>
      <AuthGate>
        <AppContent />
      </AuthGate>
    </ClerkProvider>
  )
}
```

### Auth Gate Component

```tsx
import { SignedIn, SignedOut, SignIn, useAuth } from '@clerk/clerk-react'

function AuthGate({ children }) {
  const { isLoaded } = useAuth()

  if (!isLoaded) {
    return <LoadingSpinner />
  }

  return (
    <>
      <SignedIn>{children}</SignedIn>
      <SignedOut>
        <SignIn routing="hash" />
      </SignedOut>
    </>
  )
}
```

### Modify: connector.ts

```typescript
async fetchCredentials() {
  // Dev mode bypass
  if (import.meta.env.VITE_SKIP_AUTH === 'true') {
    // Use existing local dev secret
    return this.getLocalDevCredentials()
  }

  // Get Clerk token
  const clerk = window.Clerk
  if (!clerk?.session) {
    throw new Error('Not authenticated - please sign in')
  }

  const clerkToken = await clerk.session.getToken()
  if (!clerkToken) {
    throw new Error('Failed to get authentication token')
  }

  // Exchange for PowerSync token
  const response = await fetch(`${this.apiUrl}/auth/powersync-token`, {
    method: 'POST',
    headers: {
      'Authorization': `Bearer ${clerkToken}`,
      'Content-Type': 'application/json'
    }
  })

  if (!response.ok) {
    if (response.status === 401) {
      throw new Error('Authentication expired - please sign in again')
    }
    throw new Error(`Failed to get sync token: ${response.status}`)
  }

  const { token } = await response.json()
  return {
    endpoint: this.powerSyncUrl,
    token,
  }
}

private getLocalDevCredentials() {
  // Existing logic for local dev with hardcoded secret
  const secret = jose.base64url.decode(JWT_SECRET)
  // ... generate token locally
}
```

### Error Boundary

Wrap auth components in error boundary to handle auth failures gracefully:

```tsx
<ErrorBoundary fallback={<AuthErrorFallback />}>
  <ClerkProvider>
    ...
  </ClerkProvider>
</ErrorBoundary>
```

## Environment Variables

### Frontend (.env files)

| Variable | Description | Where |
|----------|-------------|-------|
| `VITE_CLERK_PUBLISHABLE_KEY` | Clerk publishable key (safe to expose) | .env.dev, .env.prod |
| `VITE_SKIP_AUTH` | Set to `true` to bypass auth | .env.development only |

### Backend (Doppler)

| Variable | Description |
|----------|-------------|
| `CLERK_SECRET_KEY` | Clerk secret key for JWT validation |
| `CLERK_JWKS_URL` | Clerk JWKS endpoint (or derive from domain) |

## PowerSync JWT Claims

The backend-issued PowerSync JWT must include:

```json
{
  "sub": "user_clerk123abc",
  "user_id": "user_clerk123abc",
  "aud": "https://xxx.powersync.journeyapps.com",
  "iat": 1234567890,
  "exp": 1234654290
}
```

The `user_id` claim enables per-user sync rules in Phase 2.

## Implementation Phases

### Phase 1: Basic Auth (this ticket)

1. Create Clerk project, configure application
2. Add Clerk SDK to frontend
3. Implement `IClerkAuthService` in backend
4. Add `/api/auth/powersync-token` endpoint
5. Update `ApiKeyAuthenticationMiddleware` for dual auth
6. Update connector to fetch token via backend
7. Add `VITE_SKIP_AUTH` bypass for local dev
8. Test login flow end-to-end

### Phase 2: Multi-User (future ticket)

1. Add `UserId` column to all entities
2. Update services to filter by user ID
3. Update PowerSync sync rules for per-user buckets
4. Migration script to assign existing data to user
5. Update tests for multi-user scenarios

## Security Notes

- Clerk JWTs validated via asymmetric keys (JWKS), automatically rotated
- PowerSync JWTs use HS256 with secret only known to backend
- API key auth preserved for admin scripts/service calls
- HTTPS required for all token exchanges
- Clerk handles password hashing, MFA, session management

## Testing Strategy

| Test Type | Coverage |
|-----------|----------|
| Unit | ClerkAuthService token validation, JWT generation |
| Integration | `/auth/powersync-token` endpoint returns valid JWT |
| E2E | Login → data syncs → logout |
| Dev mode | App works with `VITE_SKIP_AUTH=true` |

## Open Questions for Phase 2

- Migration strategy for existing single-user data
- Whether to add `UserId` as nullable or with default
- Sync rule bucket structure for multi-user
