import { useEffect } from 'react'
import {
  HouseDoorFill,
  InboxFill,
  FunnelFill,
  LightningFill,
  Check2Square,
  FolderFill,
  TagsFill,
  Clock,
  Book,
  CalendarCheck,
  Database,
  BoxArrowRight,
} from 'react-bootstrap-icons'
import { Outlet, NavLink, Link } from 'react-router'
import { clsx } from 'clsx'
import { useSignOut } from '@/components/auth'
import { useInboxItems } from '@/features/inbox'
import { setBadgeCount, isElectron } from '@/lib/electron'
import { MobileNav } from './MobileNav'

const mainNavItems = [
  { to: '/', icon: HouseDoorFill, label: 'Home' },
  { to: '/inbox', icon: InboxFill, label: 'Inbox', showBadge: true },
  { to: '/process', icon: FunnelFill, label: 'Process' },
  { to: '/next-actions', icon: LightningFill, label: 'Next Actions' },
  { to: '/tasks', icon: Check2Square, label: 'All Tasks' },
  { to: '/projects', icon: FolderFill, label: 'Projects' },
  { to: '/contexts', icon: TagsFill, label: 'Contexts' },
  { to: '/someday-maybe', icon: Clock, label: 'Someday/Maybe' },
  { to: '/reference', icon: Book, label: 'Reference' },
]

const secondaryNavItems = [
  { to: '/weekly-review', icon: CalendarCheck, label: 'Weekly Review' },
]

const adminNavItems = [
  { to: '/admin', icon: Database, label: 'Seed Data', subtitle: 'Admin' },
]

export function Layout() {
  const { items } = useInboxItems()
  const { signOut, isSigningOut } = useSignOut()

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
          <Link to="/" className="nav-brand">OpenGTD</Link>
        </div>

        <nav className="nav-scrollable">
          {/* Main nav items */}
          {mainNavItems.map(({ to, icon: Icon, label, showBadge }) => (
            <div key={to} className="nav-item">
              <NavLink
                to={to}
                end={to === '/'}
                className={({ isActive }) => clsx('nav-link', isActive && 'active')}
              >
                <Icon className="bi" size={20} />
                {label}
                {showBadge && items.length > 0 && (
                  <span className="nav-badge">{items.length}</span>
                )}
              </NavLink>
            </div>
          ))}

          {/* Secondary nav items (Weekly Review) */}
          {secondaryNavItems.map(({ to, icon: Icon, label }) => (
            <div key={to} className="nav-item nav-section-divider">
              <NavLink
                to={to}
                className={({ isActive }) => clsx('nav-link', isActive && 'active')}
              >
                <Icon className="bi" size={20} />
                {label}
              </NavLink>
            </div>
          ))}

          {/* Admin nav items */}
          {adminNavItems.map(({ to, icon: Icon, label, subtitle }) => (
            <div key={to} className="nav-item nav-section-divider">
              <NavLink
                to={to}
                className={({ isActive }) => clsx('nav-link nav-link-muted', isActive && 'active')}
              >
                <Icon className="bi" size={20} />
                {label}
                {subtitle && <span className="nav-link-subtitle">{subtitle}</span>}
              </NavLink>
            </div>
          ))}

          {/* Sign out */}
          <div className="nav-item nav-section-divider">
            <button
              onClick={signOut}
              disabled={isSigningOut}
              className="nav-link nav-link-muted"
            >
              <BoxArrowRight className="bi" size={20} />
              {isSigningOut ? 'Signing out...' : 'Sign Out'}
            </button>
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
