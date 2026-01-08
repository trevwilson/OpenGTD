import { useEffect } from 'react'
import { Outlet, NavLink } from 'react-router-dom'
import {
  Inbox,
  ListChecks,
  FolderKanban,
  Tags,
  Clock,
  BookOpen,
  CalendarCheck,
  Database,
  Zap,
  Home,
  Filter,
} from 'lucide-react'
import { useInboxItems } from '@/hooks'
import { setBadgeCount, isElectron } from '@/lib/electron'
import { MobileNav } from './MobileNav'

const mainNavItems = [
  { to: '/', icon: Home, label: 'Home' },
  { to: '/inbox', icon: Inbox, label: 'Inbox', showBadge: true },
  { to: '/process', icon: Filter, label: 'Process' },
  { to: '/next-actions', icon: Zap, label: 'Next Actions' },
  { to: '/tasks', icon: ListChecks, label: 'All Tasks' },
  { to: '/projects', icon: FolderKanban, label: 'Projects' },
  { to: '/contexts', icon: Tags, label: 'Contexts' },
  { to: '/someday-maybe', icon: Clock, label: 'Someday/Maybe' },
  { to: '/reference', icon: BookOpen, label: 'Reference' },
]

const secondaryNavItems = [
  { to: '/weekly-review', icon: CalendarCheck, label: 'Weekly Review' },
]

const adminNavItems = [
  { to: '/admin', icon: Database, label: 'Seed Data', subtitle: 'Admin' },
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
      <aside className="hidden md:flex w-64 bg-ir-bg border-r border-ir-border flex-col">
        {/* Logo */}
        <div className="p-4 border-b border-ir-border">
          <h1 className="text-lg font-semibold text-ir-text">GTD App</h1>
        </div>

        {/* Navigation */}
        <nav className="flex-1 p-2 overflow-y-auto">
          {/* Main nav items */}
          <div className="space-y-0.5 pt-2">
            {mainNavItems.map(({ to, icon: Icon, label, showBadge }) => (
              <NavLink
                key={to}
                to={to}
                end={to === '/'}
                className={({ isActive }) =>
                  `flex items-center gap-3 px-3 h-11 rounded-md text-sm font-medium transition-colors ${
                    isActive
                      ? 'bg-ir-accent-muted text-ir-accent'
                      : 'text-ir-text-secondary hover:bg-ir-surface-hover hover:text-ir-text'
                  }`
                }
              >
                {({ isActive }) => (
                  <>
                    <Icon className={`w-5 h-5 ${isActive ? 'opacity-100' : 'opacity-70'}`} />
                    {label}
                    {showBadge && items.length > 0 && (
                      <span className="ml-auto text-[0.625rem] font-semibold px-1.5 py-0.5 rounded-lg bg-ir-danger text-white min-w-5 text-center">
                        {items.length}
                      </span>
                    )}
                  </>
                )}
              </NavLink>
            ))}
          </div>

          {/* Section divider + Secondary nav items (Weekly Review) */}
          <div className="mt-3 pt-3 border-t border-ir-border space-y-0.5">
            {secondaryNavItems.map(({ to, icon: Icon, label }) => (
              <NavLink
                key={to}
                to={to}
                className={({ isActive }) =>
                  `flex items-center gap-3 px-3 h-11 rounded-md text-sm font-medium transition-colors ${
                    isActive
                      ? 'bg-ir-accent-muted text-ir-accent'
                      : 'text-ir-text-secondary hover:bg-ir-surface-hover hover:text-ir-text'
                  }`
                }
              >
                {({ isActive }) => (
                  <>
                    <Icon className={`w-5 h-5 ${isActive ? 'opacity-100' : 'opacity-70'}`} />
                    {label}
                  </>
                )}
              </NavLink>
            ))}
          </div>

          {/* Section divider + Admin nav items */}
          <div className="mt-3 pt-3 border-t border-ir-border space-y-0.5">
            {adminNavItems.map(({ to, icon: Icon, label, subtitle }) => (
              <NavLink
                key={to}
                to={to}
                className={({ isActive }) =>
                  `flex items-center gap-3 px-3 h-11 rounded-md text-sm font-medium transition-colors ${
                    isActive
                      ? 'bg-ir-accent-muted text-ir-accent'
                      : 'text-ir-text-muted hover:bg-ir-surface-hover hover:text-ir-text'
                  }`
                }
              >
                {({ isActive }) => (
                  <>
                    <Icon className={`w-5 h-5 ${isActive ? 'opacity-100' : 'opacity-70'}`} />
                    {label}
                    {subtitle && (
                      <span className="ml-auto text-[0.6875rem] text-ir-text-muted uppercase tracking-wide">
                        {subtitle}
                      </span>
                    )}
                  </>
                )}
              </NavLink>
            ))}
          </div>
        </nav>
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
