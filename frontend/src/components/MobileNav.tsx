import { useState } from 'react'
import {
  InboxFill,
  Check2Square,
  LightningFill,
  FolderFill,
  PlusLg,
} from 'react-bootstrap-icons'
import { NavLink } from 'react-router'
import { useCreateInboxItem } from '@/features/inbox'

const mobileNavItems = [
  { to: '/inbox', icon: InboxFill, label: 'Inbox' },
  { to: '/next-actions', icon: Check2Square, label: 'Actions' },
  { to: '/process', icon: LightningFill, label: 'Process' },
  { to: '/projects', icon: FolderFill, label: 'Projects' },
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
      void handleCapture()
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
            <Icon size={24} />
            <span className="mobile-nav-label">{label}</span>
          </NavLink>
        ))}
        <button
          className="mobile-nav-item mobile-fab"
          onClick={() => setShowCapture(true)}
          aria-label="Quick capture"
        >
          <PlusLg size={24} />
        </button>
      </nav>

      {/* Quick capture overlay */}
      {showCapture && (
        <div
          className="mobile-capture-overlay"
          onClick={() => setShowCapture(false)}
          onKeyDown={(e) => e.key === 'Escape' && setShowCapture(false)}
          role="button"
          tabIndex={-1}
          aria-label="Close quick capture"
        >
          <div className="mobile-capture-sheet" role="presentation" onClick={(e) => e.stopPropagation()}>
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
