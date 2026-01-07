import { useState, useEffect, useRef } from 'react'
import { useCreateInboxItem } from '@/hooks'

/**
 * Standalone quick capture popup for Electron global shortcut.
 * This is a minimal, focused UI for rapid inbox capture.
 */
export function QuickCapturePage() {
  const [title, setTitle] = useState('')
  const inputRef = useRef<HTMLInputElement>(null)
  const createInbox = useCreateInboxItem()

  useEffect(() => {
    // Auto-focus input when page loads
    inputRef.current?.focus()
  }, [])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!title.trim()) return

    await createInbox.mutateAsync({ title: title.trim() })
    setTitle('')

    // Close the window after capture
    window.electronAPI?.closeQuickCapture()
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Escape') {
      window.electronAPI?.closeQuickCapture()
    }
  }

  return (
    <div
      className="quick-capture-container"
      onKeyDown={handleKeyDown}
    >
      <form onSubmit={handleSubmit} className="quick-capture-form">
        <input
          ref={inputRef}
          type="text"
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          placeholder="Quick capture..."
          className="quick-capture-input"
          autoFocus
        />
        <button
          type="submit"
          disabled={!title.trim() || createInbox.isPending}
          className="quick-capture-button"
        >
          {createInbox.isPending ? '...' : '+'}
        </button>
      </form>
      <div className="quick-capture-hint">
        Press <kbd>Enter</kbd> to save, <kbd>Esc</kbd> to close
      </div>

      <style>{`
        .quick-capture-container {
          background: rgba(26, 26, 46, 0.95);
          backdrop-filter: blur(10px);
          border-radius: 12px;
          padding: 1rem;
          border: 1px solid rgba(74, 222, 128, 0.2);
          box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.5);
          font-family: system-ui, -apple-system, sans-serif;
          color: #e2e8f0;
          width: 100%;
          height: 100%;
          box-sizing: border-box;
          display: flex;
          flex-direction: column;
          justify-content: center;
        }

        .quick-capture-form {
          display: flex;
          gap: 0.5rem;
        }

        .quick-capture-input {
          flex: 1;
          background: rgba(255, 255, 255, 0.1);
          border: 1px solid rgba(255, 255, 255, 0.2);
          border-radius: 8px;
          padding: 0.75rem 1rem;
          font-size: 1rem;
          color: #e2e8f0;
          outline: none;
          transition: border-color 0.2s;
        }

        .quick-capture-input:focus {
          border-color: #4ade80;
        }

        .quick-capture-input::placeholder {
          color: rgba(255, 255, 255, 0.4);
        }

        .quick-capture-button {
          background: #4ade80;
          color: #1a1a2e;
          border: none;
          border-radius: 8px;
          width: 44px;
          height: 44px;
          font-size: 1.5rem;
          font-weight: bold;
          cursor: pointer;
          transition: background-color 0.2s;
        }

        .quick-capture-button:hover {
          background: #22c55e;
        }

        .quick-capture-button:disabled {
          background: rgba(74, 222, 128, 0.5);
          cursor: not-allowed;
        }

        .quick-capture-hint {
          margin-top: 0.5rem;
          font-size: 0.75rem;
          color: rgba(255, 255, 255, 0.4);
          text-align: center;
        }

        .quick-capture-hint kbd {
          background: rgba(255, 255, 255, 0.1);
          padding: 0.1em 0.4em;
          border-radius: 4px;
          font-family: inherit;
        }
      `}</style>
    </div>
  )
}

export default QuickCapturePage
