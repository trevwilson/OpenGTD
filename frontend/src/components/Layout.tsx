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
import { clsx } from 'clsx'
import { useInboxItems } from '@/features/inbox'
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
    <div className="theme-ink-refined page">
      {/* Sidebar */}
      <aside className="ir-sidebar">
        <div className="nav-header">
          <a href="/" className="nav-brand">GTD App</a>
        </div>

        <nav className="nav-scrollable">
          {/* Main nav items */}
          <div>
            {mainNavItems.map(({ to, icon: Icon, label, showBadge }) => (
              <div key={to} className="nav-item">
                <NavLink
                  to={to}
                  end={to === '/'}
                  className={({ isActive }) => clsx('nav-link', isActive && 'active')}
                >
                  <Icon className="bi" width={20} height={20} />
                  {label}
                  {showBadge && items.length > 0 && (
                    <span className="nav-badge">{items.length}</span>
                  )}
                </NavLink>
              </div>
            ))}
          </div>

          {/* Secondary nav items (Weekly Review) */}
          <div className="nav-section-divider">
            {secondaryNavItems.map(({ to, icon: Icon, label }) => (
              <div key={to} className="nav-item">
                <NavLink
                  to={to}
                  className={({ isActive }) => clsx('nav-link', isActive && 'active')}
                >
                  <Icon className="bi" width={20} height={20} />
                  {label}
                </NavLink>
              </div>
            ))}
          </div>

          {/* Admin nav items */}
          <div className="nav-section-divider">
            {adminNavItems.map(({ to, icon: Icon, label, subtitle }) => (
              <div key={to} className="nav-item">
                <NavLink
                  to={to}
                  className={({ isActive }) => clsx('nav-link nav-link-muted', isActive && 'active')}
                >
                  <Icon className="bi" width={20} height={20} />
                  {label}
                  {subtitle && <span className="nav-link-subtitle">{subtitle}</span>}
                </NavLink>
              </div>
            ))}
          </div>
        </nav>
      </aside>

      {/* Main content */}
      <main className="ir-main-content">
        <Outlet />
      </main>

      {/* Mobile bottom navigation */}
      <MobileNav />
    </div>
  )
}
