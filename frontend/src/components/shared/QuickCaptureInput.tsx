import { useState, useRef, useEffect } from 'react'
import { useCreateInboxItem } from '@/hooks'

export function QuickCaptureInput() {
  const [value, setValue] = useState('')
  const [isFocused, setIsFocused] = useState(false)
  const inputRef = useRef<HTMLInputElement>(null)
  const createItem = useCreateInboxItem()

  // Global keyboard shortcut: press '/' to focus capture input
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === '/' && !isFocused && document.activeElement?.tagName !== 'INPUT' && document.activeElement?.tagName !== 'TEXTAREA') {
        e.preventDefault()
        inputRef.current?.focus()
      }
    }
    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [isFocused])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!value.trim()) return

    await createItem.mutateAsync({
      title: value.trim(),
    })
    setValue('')
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Escape') {
      setValue('')
      inputRef.current?.blur()
    }
  }

  return (
    <form onSubmit={handleSubmit} className="ir-quick-capture">
      <div className="ir-quick-capture-wrapper">
        <input
          ref={inputRef}
          type="text"
          value={value}
          onChange={(e) => setValue(e.target.value)}
          onFocus={() => setIsFocused(true)}
          onBlur={() => setIsFocused(false)}
          onKeyDown={handleKeyDown}
          placeholder="Quick capture... (press / to focus)"
          className="ir-input ir-quick-capture-input"
          disabled={createItem.isPending}
        />
        {value && (
          <button
            type="submit"
            className="ir-btn ir-btn-primary ir-btn-sm ir-quick-capture-submit"
            disabled={createItem.isPending}
          >
            {createItem.isPending ? 'Adding...' : 'Add'}
          </button>
        )}
      </div>
      {!isFocused && !value && (
        <span className="ir-quick-capture-hint">
          Press <kbd className="ir-kbd">/</kbd> to capture
        </span>
      )}
    </form>
  )
}

export default QuickCaptureInput
