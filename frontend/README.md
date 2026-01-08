# GTD App Frontend

React + TypeScript frontend for the GTD application with offline-first sync via PowerSync.

## Tech Stack

- **React 19** with TypeScript
- **Vite** for fast development and building
- **Tailwind CSS 4** for styling
- **PowerSync** for offline-first sync with PostgreSQL
- **React Router** for navigation
- **TanStack Query** for server state management

## Development

```bash
# Install dependencies
npm install

# Start dev server (port 3000)
npm run dev

# Build for production
npm run build

# Preview production build
npm run preview
```

## Project Structure

```
src/
├── components/     # Shared UI components
├── features/       # Feature-specific components and hooks
├── hooks/          # Shared React hooks
├── lib/            # PowerSync setup, utilities
├── types/          # TypeScript type definitions
├── App.tsx         # Root component with providers
├── router.tsx      # Route definitions
└── main.tsx        # Entry point
```

## Working with the Backend

The Vite dev server proxies `/api` requests to the backend at `http://localhost:5272`.

For HTTPS development, set the `VITE_API_URL` environment variable:

```bash
VITE_API_URL=https://localhost:7027 npm run dev
```

## VS Code Integration

Press **F5** from the workspace root to start both frontend and backend with hot reload. See `.vscode/tasks.json` for the full configuration.
