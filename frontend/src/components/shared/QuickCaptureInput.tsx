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
    <form onSubmit={handleSubmit} className="ir-quick-capture-form">
      <input
        ref={inputRef}
        type="text"
        value={value}
        onChange={(e) => setValue(e.target.value)}
        onFocus={() => setIsFocused(true)}
        onBlur={() => setIsFocused(false)}
        onKeyDown={handleKeyDown}
        placeholder="Quick capture... (@context, +project, 5min, !high)"
        className="ir-input"
        disabled={createItem.isPending}
        style={{ flex: 1 }}
      />
      <button
        type="submit"
        disabled={createItem.isPending || !value.trim()}
        className="ir-btn ir-btn-primary"
      >
        {createItem.isPending ? 'Adding...' : 'Add'}
      </button>
    </form>
  )
}

export default QuickCaptureInput
