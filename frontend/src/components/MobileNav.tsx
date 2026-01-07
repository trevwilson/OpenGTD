import { NavLink } from 'react-router-dom'
import {
  Inbox,
  CheckSquare,
  FolderKanban,
  Zap,
  Plus,
} from 'lucide-react'
import { useState } from 'react'
import { useCreateInboxItem } from '@/hooks'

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
            <Icon className="w-6 h-6" />
            <span className="mobile-nav-label">{label}</span>
          </NavLink>
        ))}
        <button
          className="mobile-nav-item mobile-fab"
          onClick={() => setShowCapture(true)}
          aria-label="Quick capture"
        >
          <Plus className="w-6 h-6" />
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

      <style>{`
        .mobile-nav {
          display: none;
          position: fixed;
          bottom: 0;
          left: 0;
          right: 0;
          background: var(--ir-bg-surface, #1a1a2e);
          border-top: 1px solid var(--ir-border, rgba(255, 255, 255, 0.1));
          padding: 0.5rem 0.25rem;
          padding-bottom: calc(0.5rem + env(safe-area-inset-bottom));
          z-index: 100;
        }

        @media (max-width: 768px) {
          .mobile-nav {
            display: flex;
            justify-content: space-around;
            align-items: center;
          }
        }

        .mobile-nav-item {
          display: flex;
          flex-direction: column;
          align-items: center;
          padding: 0.5rem;
          min-width: 48px;
          min-height: 48px;
          color: var(--ir-text-muted, rgba(255, 255, 255, 0.5));
          text-decoration: none;
          background: none;
          border: none;
          cursor: pointer;
          border-radius: 0.5rem;
          transition: color 0.2s;
        }

        .mobile-nav-item:hover,
        .mobile-nav-item:focus {
          color: var(--ir-text, #e2e8f0);
        }

        .mobile-nav-item.active {
          color: var(--ir-accent, #4ade80);
        }

        .mobile-nav-label {
          font-size: 0.65rem;
          margin-top: 0.25rem;
          font-weight: 500;
        }

        .mobile-fab {
          background: var(--ir-accent, #4ade80);
          color: var(--ir-bg, #0f0f1a);
          border-radius: 50%;
          width: 56px;
          height: 56px;
          margin-top: -1.5rem;
          box-shadow: 0 4px 12px rgba(74, 222, 128, 0.3);
        }

        .mobile-fab:hover {
          background: #22c55e;
        }

        .mobile-capture-overlay {
          position: fixed;
          inset: 0;
          background: rgba(0, 0, 0, 0.5);
          z-index: 200;
          display: flex;
          align-items: flex-end;
        }

        .mobile-capture-sheet {
          width: 100%;
          background: var(--ir-bg-surface, #1a1a2e);
          padding: 1.5rem;
          padding-bottom: calc(1.5rem + env(safe-area-inset-bottom));
          border-radius: 1rem 1rem 0 0;
          display: flex;
          flex-direction: column;
          gap: 1rem;
        }

        .mobile-capture-input {
          width: 100%;
          padding: 1rem;
          background: var(--ir-bg, #0f0f1a);
          border: 1px solid var(--ir-border, rgba(255, 255, 255, 0.1));
          border-radius: 0.5rem;
          color: var(--ir-text, #e2e8f0);
          font-size: 1rem;
          outline: none;
        }

        .mobile-capture-input:focus {
          border-color: var(--ir-accent, #4ade80);
        }

        .mobile-capture-button {
          width: 100%;
          padding: 1rem;
          background: var(--ir-accent, #4ade80);
          color: var(--ir-bg, #0f0f1a);
          border: none;
          border-radius: 0.5rem;
          font-size: 1rem;
          font-weight: 600;
          cursor: pointer;
        }

        .mobile-capture-button:disabled {
          opacity: 0.5;
          cursor: not-allowed;
        }
      `}</style>
    </>
  )
}
