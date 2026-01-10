# PowerSync Authentication Strategy

## Overview

PowerSync requires JWT authentication for client connections. This document covers the authentication options for different deployment scenarios.

## Current Development Setup

The development config (`powersync/config.yaml`) uses a static HS256 key:

```yaml
client_auth:
  audience: ["http://localhost:8080"]
  jwks:
    keys:
      - kty: oct
        alg: HS256
        kid: powersync-dev
        k: cG93ZXJzeW5jLWRldi1zZWNyZXQta2V5LW1pbi0zMi1jaGFycw  # "powersync-dev-secret-key-min-32-chars"
```

**This is NOT suitable for production.**

## Production Options

### Option 1: HS256 with Environment Variable (Recommended for Single-User)

The simplest secure approach for a personal GTD app.

**Setup:**

1. Generate a strong secret (32+ characters):
   ```bash
   openssl rand -base64 32
   ```

2. Base64url encode it for the JWKS config:
   ```bash
   echo -n "your-secret-here" | base64 | tr '+/' '-_' | tr -d '='
   ```

3. Create `powersync/config.prod.yaml`:
   ```yaml
   client_auth:
     audience: ["https://your-powersync-domain.com"]
     jwks:
       keys:
         - kty: oct
           alg: HS256
           kid: powersync-prod-v1
           k: ${POWERSYNC_JWT_SECRET_B64}  # Set via environment variable
   ```

4. Configure the frontend to generate tokens with the same secret.

**Pros:** Simple, no key management infrastructure needed.
**Cons:** Secret must be shared between PowerSync and token generator.

### Option 2: RS256 with JWKS Endpoint (Recommended for Multi-User)

More secure approach using asymmetric keys.

**Setup:**

1. Generate RSA key pair:
   ```bash
   openssl genrsa -out private.pem 2048
   openssl rsa -in private.pem -pubout -out public.pem
   ```

2. Backend exposes JWKS endpoint at `/.well-known/jwks.json`

3. Configure PowerSync to fetch keys:
   ```yaml
   client_auth:
     audience: ["https://your-powersync-domain.com"]
     jwks_uri: https://your-backend.com/.well-known/jwks.json
   ```

**Pros:** Private key never leaves backend, supports key rotation.
**Cons:** Requires backend endpoint, more complex setup.

### Option 3: Static Mode (Simplest, Single-User Only)

For truly personal deployments where the app only runs on your own devices.

PowerSync can be configured without authentication if running on a private network or with network-level security (VPN, Tailscale, etc.).

**Not recommended for internet-exposed deployments.**

## Token Generation

Regardless of which option you choose, the frontend needs to generate JWT tokens.

### Frontend Token Generation (HS256)

```typescript
// lib/auth.ts
import { SignJWT } from 'jose'

const secret = new TextEncoder().encode(process.env.POWERSYNC_JWT_SECRET)

export async function generatePowerSyncToken(): Promise<string> {
  return new SignJWT({
    sub: 'user-1',  // User identifier
  })
    .setProtectedHeader({ alg: 'HS256', kid: 'powersync-prod-v1' })
    .setIssuedAt()
    .setExpirationTime('1h')
    .setAudience('https://your-powersync-domain.com')
    .sign(secret)
}
```

### PowerSync Connector Update

Update `frontend/src/lib/powersync/connector.ts` to use real tokens:

```typescript
async fetchCredentials(): Promise<PowerSyncCredentials> {
  const token = await generatePowerSyncToken()
  return {
    endpoint: import.meta.env.VITE_POWERSYNC_URL,
    token,
  }
}
```

## Deployment Checklist

- [ ] Generate production secret/keys
- [ ] Create production PowerSync config
- [ ] Update frontend token generation
- [ ] Set environment variables in deployment
- [ ] Update audience URLs to production domains
- [ ] Test token validation end-to-end

## Security Considerations

1. **Never commit secrets** - Use environment variables
2. **Rotate keys periodically** - Use `kid` (key ID) to support rotation
3. **Short token expiry** - 1 hour or less, frontend refreshes as needed
4. **HTTPS only** - All production traffic must be encrypted
