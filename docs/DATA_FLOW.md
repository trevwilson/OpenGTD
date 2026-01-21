# Data Flow Architecture

This document describes how data flows through the GTD application, from user interactions to persistent storage and back.

## Overview

The application uses an **offline-first architecture** powered by PowerSync. Data is stored locally in SQLite (browser) and synced bidirectionally with PostgreSQL (server) through PowerSync Cloud.

```
┌─────────────────────────────────────────────────────────────────────┐
│                         User Interface                              │
│                    React + TypeScript + Vite                        │
└─────────────────────────────────┬───────────────────────────────────┘
                                  │
                    ┌─────────────▼─────────────┐
                    │     PowerSync Hooks       │
                    │  useQuery() / useStatus() │
                    └─────────────┬─────────────┘
                                  │
┌─────────────────────────────────▼───────────────────────────────────┐
│                    PowerSync Local Database                         │
│              SQLite (WASQLite + OPFS for multi-tab)                 │
│                                                                     │
│   • Instant reads (no network latency)                              │
│   • Optimistic writes (UI updates immediately)                      │
│   • CRUD operations tracked for sync                                │
└──────────────────┬──────────────────────────────▲───────────────────┘
                   │                              |
            ┌──────▼──────┐                ┌──────┴──────┐
            │   UPLOAD    │                │  DOWNLOAD   │
            │  (writes)   │                │  (sync)     │
            └──────┬──────┘                └──────▲──────┘
                   │                              │
                   │  BackendConnector            │  sync-rules.yaml
                   │  transforms & sends          │  defines queries
                   │                              │
            ┌──────▼──────────────────────────────┴──────┐
            │           PowerSync Cloud                  │
            │                                            │
            │   • Bi-directional sync                    │
            │   • Conflict resolution (last-write-wins)  │
            │   • Change detection & propagation         │
            └─────────────────────┬──────────────────────┘
                                  │
                    ┌─────────────▼─────────────┐
                    │    .NET Backend API       │
                    │    /api/* endpoints       │
                    └─────────────┬─────────────┘
                                  │
                    ┌─────────────▼─────────────┐
                    │     Service Layer         │
                    │  Validation & Business    │
                    │  Logic (EF Core)          │
                    └─────────────┬─────────────┘
                                  │
                    ┌─────────────▼─────────────┐
                    │       PostgreSQL          │
                    │    (Source of Truth)      │
                    └───────────────────────────┘
```

## Write Flow (Create/Update/Delete)

When a user modifies data, the change flows through this path:

```
User Action (e.g., create inbox item)
         │
         ▼
┌─────────────────────────────────┐
│  React Hook (useCreateInboxItem)│
│  Executes SQL against local DB  │
│  db.execute('INSERT INTO ...')  │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────┐
│  PowerSync Local DB             │
│  • Record stored immediately    │
│  • UI updates (optimistic)      │◄── User sees change instantly
│  • CRUD operation queued        │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────┐
│  BackendConnector.uploadData()  │
│  • Fetches full record          │
│  • Transforms SQLite → API fmt  │
│    - camelCase → PascalCase     │
│    - 0/1 → true/false           │
│    - Date format normalization  │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────┐
│  HTTP Request to Backend        │
│  POST /api/inbox                │
│  PUT /api/actions/{id}          │
│  DELETE /api/projects/{id}      │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────┐
│  .NET Service Layer             │
│  • Validates input              │
│  • Applies business rules       │
│  • Updates PostgreSQL           │
│  • Sets ModifiedAt timestamp    │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────┐
│  PowerSync detects DB change    │
│  via sync-rules queries         │
│  • Propagates to all clients    │
└─────────────────────────────────┘
```

### Operation Mapping

| User Action | PowerSync Op | HTTP Method | Endpoint Pattern |
|-------------|--------------|-------------|------------------|
| Create | PUT (client UUID) | POST | `/api/{resource}` |
| Update | PATCH | PUT | `/api/{resource}/{id}` |
| Delete | DELETE | DELETE | `/api/{resource}/{id}` |

## Read Flow

Reads are always local-first for instant response:

```
User navigates to page
         │
         ▼
┌─────────────────────────────────┐
│  React Component mounts         │
│  useQuery('SELECT * FROM ...')  │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────┐
│  PowerSync Local DB             │
│  • Query executes on SQLite     │◄── No network request
│  • Results returned instantly   │
│  • Reactive: re-runs on change  │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────┐
│  Component renders with data    │
│  (typically < 10ms)             │
└─────────────────────────────────┘
```

## Sync Flow (Background)

PowerSync maintains sync in the background:

```
┌─────────────────────────────────┐
│  PowerSync Connection           │
│  • WebSocket to PowerSync Cloud │
│  • Authenticated via JWT        │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────────────────────────────┐
│  Continuous Sync Loop                                   │
│                                                         │
│  DOWNLOAD (Server → Client):                            │
│  1. PowerSync Cloud queries PostgreSQL via sync-rules   │
│  2. Changed records streamed to client                  │
│  3. Local SQLite updated                                │
│  4. useQuery() hooks re-execute, UI updates             │
│                                                         │
│  UPLOAD (Client → Server):                              │
│  1. Local writes tracked as CRUD operations             │
│  2. BackendConnector transforms and sends to API        │
│  3. Backend persists to PostgreSQL                      │
│  4. Operation marked complete                           │
└─────────────────────────────────────────────────────────┘
```

## Authentication Flow

```
┌─────────────────────────────────┐
│  User signs in via Clerk        │
│  (Web: popup, Electron: OAuth)  │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────┐
│  Clerk JWT obtained             │
│  (short-lived, ~1 hour)         │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────┐
│  POST /api/auth/powersync-token │
│  Authorization: Bearer {clerk}  │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────┐
│  Backend validates Clerk JWT    │
│  Generates PowerSync JWT (HS256)│
│  • sub: userId                  │
│  • exp: 24 hours                │
│  • aud: PowerSync URL           │
└─────────────┬───────────────────┘
              │
              ▼
┌─────────────────────────────────┐
│  BackendConnector stores token  │
│  Uses for all sync operations   │
│  Auto-refreshes before expiry   │
└─────────────────────────────────┘
```

## Offline Behavior

When the device goes offline:

1. **Reads continue normally** - all data is in local SQLite
2. **Writes are queued** - CRUD operations stored locally
3. **UI remains fully functional** - optimistic updates work
4. **On reconnect** - queued writes uploaded, server changes downloaded

```
OFFLINE                              ONLINE
───────                              ──────
User creates item                    Connection restored
      │                                    │
      ▼                                    ▼
Local SQLite ◄─────────────────────► PowerSync Cloud
(stores item)                        (syncs queued items)
      │                                    │
      ▼                                    ▼
UI shows item                        Backend receives writes
(immediate)                          PostgreSQL updated
                                           │
                                           ▼
                                     Other clients see changes
```

## Multi-Client Sync

When multiple users/devices are connected:

```
CLIENT A                    SERVER                    CLIENT B
────────                    ──────                    ────────
Edit item
    │
    ▼
Local update
    │
    ▼
Upload to API ──────────────► PostgreSQL
                              updated
                                  │
                                  ▼
                              Sync-rules
                              detect change
                                  │
                    ┌─────────────┴─────────────┐
                    │                           │
                    ▼                           ▼
              Download to A               Download to B
              (confirms own edit)         (sees A's edit)
                    │                           │
                    ▼                           ▼
              UI unchanged                UI updates
              (already correct)           (reactive query)
```

## Key Files

| Component | Location |
|-----------|----------|
| PowerSync setup | `frontend/src/lib/powersync/` |
| Backend connector | `frontend/src/lib/powersync/BackendConnector.ts` |
| PowerSync schema | `frontend/src/lib/powersync/schema.ts` |
| Sync rules | `powersync/sync-rules.yaml` |
| API endpoints | `src/OpenGTD/Web/ApiEndpoints.cs` |
| Services | `src/OpenGTD/Features/*/` |
| Auth token exchange | `src/OpenGTD/Features/Auth/` |
