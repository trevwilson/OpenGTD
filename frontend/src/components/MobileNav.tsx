import { NavLink } from 'react-router-dom'
import {
  Inbox,
  CheckSquare,
  FolderKanban,
  Zap,
  Plus,
} from 'lucide-react'
import { useState } from 'react'
import { useCreateInboxItem } from '@/features/inbox'

const mobileNavItems = [
  { to: '/inbox', icon: Inbox, label: 'Inbox' },
  { to: '/next-actions', icon: CheckSquare, label: 'Actions' },
  { to: '/process', icon: Zap, label: 'Process' },
  { to: '/projects', icon: FolderKanban, label: 'Projects' },
]

export function MobileNav() {
  const [showCapture, setShowCapture] = useState(false)
  const [captureText, setCaptureText] = useState('')
  const createInbox = useCreateInboxItem()

  const handleCapture = async () => {
    if (!captureText.trim()) return
    await createInbox.mutateAsync({ title: captureText.trim() })
    setCaptureText('')
    setShowCapture(false)
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter') {
      handleCapture()
    } else if (e.key === 'Escape') {
      setShowCapture(false)
    }
  }

  return (
    <>
      {/* Mobile bottom navigation */}
      <nav className="mobile-nav">
        {mobileNavItems.map(({ to, icon: Icon, label }) => (
          <NavLink
            key={to}
            to={to}
            className={({ isActive }) =>
              `mobile-nav-item ${isActive ? 'active' : ''}`
            }
          >
            <Icon width={24} height={24} />
            <span className="mobile-nav-label">{label}</span>
          </NavLink>
        ))}
        <button
          className="mobile-nav-item mobile-fab"
          onClick={() => setShowCapture(true)}
          aria-label="Quick capture"
        >
          <Plus width={24} height={24} />
        </button>
      </nav>

      {/* Quick capture overlay */}
      {showCapture && (
        <div className="mobile-capture-overlay" onClick={() => setShowCapture(false)}>
          <div className="mobile-capture-sheet" onClick={(e) => e.stopPropagation()}>
            <input
              type="text"
              value={captureText}
              onChange={(e) => setCaptureText(e.target.value)}
              onKeyDown={handleKeyDown}
              placeholder="Quick capture..."
              className="mobile-capture-input"
              autoFocus
            />
            <button
              onClick={handleCapture}
              disabled={!captureText.trim() || createInbox.isPending}
              className="mobile-capture-button"
            >
              {createInbox.isPending ? 'Adding...' : 'Add to Inbox'}
            </button>
          </div>
        </div>
      )}
    </>
  )
}
