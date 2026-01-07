import { useEffect } from 'react'
import { Outlet, NavLink } from 'react-router-dom'
import {
  Inbox,
  CheckSquare,
  FolderKanban,
  MapPin,
  Lightbulb,
  BookOpen,
  Calendar,
  Settings,
  Zap,
} from 'lucide-react'
import { useInboxItems } from '@/hooks'
import { setBadgeCount, isElectron } from '@/lib/electron'
import { MobileNav } from './MobileNav'

const navItems = [
  { to: '/inbox', icon: Inbox, label: 'Inbox' },
  { to: '/process', icon: Zap, label: 'Process' },
  { to: '/next-actions', icon: CheckSquare, label: 'Next Actions' },
  { to: '/tasks', icon: CheckSquare, label: 'All Tasks' },
  { to: '/projects', icon: FolderKanban, label: 'Projects' },
  { to: '/contexts', icon: MapPin, label: 'Contexts' },
  { to: '/someday-maybe', icon: Lightbulb, label: 'Someday/Maybe' },
  { to: '/reference', icon: BookOpen, label: 'Reference' },
  { to: '/weekly-review', icon: Calendar, label: 'Weekly Review' },
]

export function Layout() {
  const { items } = useInboxItems()

  // Update Electron badge count when inbox count changes
  useEffect(() => {
    if (isElectron()) {
      setBadgeCount(items.length)
    }
  }, [items.length])

  return (
    <div className="theme-ink-refined flex min-h-screen">
      {/* Sidebar - hidden on mobile */}
      <aside className="hidden md:flex w-64 bg-ir-surface border-r border-ir-border flex-col">
        {/* Logo */}
        <div className="p-4 border-b border-ir-border">
          <h1 className="text-lg font-semibold text-ir-text">GTD App</h1>
        </div>

        {/* Navigation */}
        <nav className="flex-1 p-2 space-y-1">
          {navItems.map(({ to, icon: Icon, label }) => (
            <NavLink
              key={to}
              to={to}
              className={({ isActive }) =>
                `flex items-center gap-3 px-3 py-2 rounded-md text-sm font-medium transition-colors ${
                  isActive
                    ? 'bg-ir-accent-muted text-ir-accent'
                    : 'text-ir-text-secondary hover:bg-ir-surface-hover hover:text-ir-text'
                }`
              }
            >
              <Icon className="w-5 h-5" />
              {label}
            </NavLink>
          ))}
        </nav>

        {/* Footer */}
        <div className="p-2 border-t border-ir-border">
          <NavLink
            to="/admin"
            className={({ isActive }) =>
              `flex items-center gap-3 px-3 py-2 rounded-md text-sm font-medium transition-colors ${
                isActive
                  ? 'bg-ir-accent-muted text-ir-accent'
                  : 'text-ir-text-muted hover:bg-ir-surface-hover hover:text-ir-text'
              }`
            }
          >
            <Settings className="w-5 h-5" />
            Admin
          </NavLink>
        </div>
      </aside>

      {/* Main content - add bottom padding on mobile for nav */}
      <main className="flex-1 overflow-auto pb-20 md:pb-0">
        <Outlet />
      </main>

      {/* Mobile bottom navigation */}
      <MobileNav />
    </div>
  )
}
