import {
  type HTMLAttributes,
  useState,
  useRef,
  useCallback,
  useEffect,
  type KeyboardEvent,
} from 'react'
import { clsx } from 'clsx'
import { Pencil } from 'lucide-react'

interface IrInlineTextareaProps extends Omit<HTMLAttributes<HTMLDivElement>, 'onChange'> {
  value?: string
  placeholder?: string
  rows?: number
  onChange?: (value: string) => void
  onBlur?: () => void
}

export function IrInlineTextarea({
  value = '',
  placeholder = 'Click to edit...',
  rows = 3,
  className,
  onChange,
  onBlur,
  ...props
}: IrInlineTextareaProps) {
  const [isEditing, setIsEditing] = useState(false)
  const [editValue, setEditValue] = useState(value)
  const textareaRef = useRef<HTMLTextAreaElement>(null)

  useEffect(() => {
    setEditValue(value)
  }, [value])

  useEffect(() => {
    if (isEditing && textareaRef.current) {
      textareaRef.current.focus()
      textareaRef.current.select()
    }
  }, [isEditing])

  const handleStartEdit = useCallback(() => {
    setIsEditing(true)
    setEditValue(value)
  }, [value])

  const handleSave = useCallback(() => {
    setIsEditing(false)
    if (editValue !== value) {
      onChange?.(editValue)
    }
    onBlur?.()
  }, [editValue, value, onChange, onBlur])

  const handleCancel = useCallback(() => {
    setIsEditing(false)
    setEditValue(value)
    onBlur?.()
  }, [value, onBlur])

  const handleKeyDown = useCallback(
    (e: KeyboardEvent<HTMLTextAreaElement>) => {
      if (e.key === 'Escape') {
        handleCancel()
      }
      // Allow Enter for newlines, use Ctrl+Enter or blur to save
      if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) {
        handleSave()
      }
    },
    [handleSave, handleCancel]
  )

  if (isEditing) {
    return (
      <textarea
        ref={textareaRef}
        className={clsx('ir-inline-textarea ir-inline-textarea-editing', className)}
        value={editValue}
        placeholder={placeholder}
        rows={rows}
        onChange={(e) => setEditValue(e.target.value)}
        onBlur={handleSave}
        onKeyDown={handleKeyDown}
      />
    )
  }

  return (
    <div
      className={clsx('ir-inline-textarea ir-inline-textarea-display', className)}
      onClick={handleStartEdit}
      onKeyDown={(e) => e.key === 'Enter' && handleStartEdit()}
      tabIndex={0}
      role="button"
      {...props}
    >
      {value ? (
        <span className="ir-inline-textarea-value">{value}</span>
      ) : (
        <span className="ir-inline-textarea-placeholder">{placeholder}</span>
      )}
      <Pencil className="ir-inline-textarea-hint" width={14} height={14} />
    </div>
  )
}
