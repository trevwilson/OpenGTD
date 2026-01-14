import { createHashRouter } from 'react-router'
import { RootLayout } from './components/RootLayout'
import { ProtectedLayout } from './components/auth/ProtectedLayout'
import { SignInPage } from './components/auth/SignInPage'
import { Layout } from './components/Layout'
import { HomePage } from './features/home/HomePage'
import { InboxPage } from './features/inbox/InboxPage'
import { ProcessPage } from './features/processing/ProcessPage'
import { NextActionsPage } from './features/actions/NextActionsPage'
import { TasksPage } from './features/actions/TasksPage'
import { ProjectsPage } from './features/projects/ProjectsPage'
import { ProjectDetailPage } from './features/projects/ProjectDetailPage'
import { ContextsPage } from './features/contexts/ContextsPage'
import { SomedayMaybePage } from './features/someday-maybe/SomedayMaybePage'
import { ReferencePage } from './features/reference/ReferencePage'
import { WeeklyReviewPage } from './features/weekly-review/WeeklyReviewPage'
import { AdminPage } from './features/admin/AdminPage'
import { QuickCapturePage } from './features/quick-capture/QuickCapturePage'

// Use HashRouter for Electron compatibility (file:// protocol doesn't work with BrowserRouter)
// Structure:
//   RootLayout - provides ClerkProvider + PowerSyncProvider
//   ├── /sign-in - public sign-in page
//   └── ProtectedLayout - requires auth, redirects to /sign-in if not
//       ├── /quick-capture
//       └── / (Layout with sidebar)
//           └── all app routes
export const router = createHashRouter([
  {
    element: <RootLayout />,
    children: [
      // Public routes
      {
        path: '/sign-in',
        element: <SignInPage />,
      },
      // Protected routes
      {
        element: <ProtectedLayout />,
        children: [
          {
            path: '/quick-capture',
            element: <QuickCapturePage />,
          },
          {
            path: '/',
            element: <Layout />,
            children: [
              {
                index: true,
                element: <HomePage />,
              },
              {
                path: 'inbox',
                element: <InboxPage />,
              },
              {
                path: 'process',
                element: <ProcessPage />,
              },
              {
                path: 'process/:id',
                element: <ProcessPage />,
              },
              {
                path: 'next-actions',
                element: <NextActionsPage />,
              },
              {
                path: 'tasks',
                element: <TasksPage />,
              },
              {
                path: 'projects',
                element: <ProjectsPage />,
              },
              {
                path: 'projects/:id',
                element: <ProjectDetailPage />,
              },
              {
                path: 'contexts',
                element: <ContextsPage />,
              },
              {
                path: 'someday-maybe',
                element: <SomedayMaybePage />,
              },
              {
                path: 'reference',
                element: <ReferencePage />,
              },
              {
                path: 'weekly-review',
                element: <WeeklyReviewPage />,
              },
              {
                path: 'admin',
                element: <AdminPage />,
              },
            ],
          },
        ],
      },
    ],
  },
])
