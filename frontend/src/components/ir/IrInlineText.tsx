import {
  type HTMLAttributes,
  useState,
  useRef,
  useCallback,
  useEffect,
  useImperativeHandle,
  forwardRef,
  type KeyboardEvent,
  type Ref,
} from 'react'
import { clsx } from 'clsx'
import { Pencil } from 'lucide-react'

export type IrInlineTextSize = 'small' | 'default' | 'large' | 'title'

export interface IrInlineTextHandle {
  focus: () => void
}

interface IrInlineTextProps extends Omit<HTMLAttributes<HTMLDivElement>, 'onChange'> {
  value?: string
  placeholder?: string
  size?: IrInlineTextSize
  keyboardHint?: string
  onChange?: (value: string) => void
  onBlur?: () => void
}

export const IrInlineText = forwardRef(function IrInlineText(
  {
    value = '',
    placeholder = 'Click to edit...',
    size = 'default',
    keyboardHint,
    className,
    onChange,
    onBlur,
    ...props
  }: IrInlineTextProps,
  ref: Ref<IrInlineTextHandle>
) {
  const [isEditing, setIsEditing] = useState(false)
  const [editValue, setEditValue] = useState(value)
  const inputRef = useRef<HTMLInputElement>(null)

  useEffect(() => {
    setEditValue(value)
  }, [value])

  useEffect(() => {
    if (isEditing && inputRef.current) {
      inputRef.current.focus()
      inputRef.current.select()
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
    (e: KeyboardEvent<HTMLInputElement>) => {
      if (e.key === 'Enter') {
        handleSave()
      } else if (e.key === 'Escape') {
        handleCancel()
      }
    },
    [handleSave, handleCancel]
  )

  // Expose focus method via ref for keyboard shortcuts
  useImperativeHandle(ref, () => ({
    focus: handleStartEdit,
  }), [handleStartEdit])

  const sizeClass = {
    small: 'ir-inline-text-small',
    default: 'ir-inline-text-default',
    large: 'ir-inline-text-large',
    title: 'ir-inline-text-title',
  }[size]

  if (isEditing) {
    return (
      <input
        ref={inputRef}
        type="text"
        className={clsx('ir-inline-text ir-inline-text-editing', sizeClass, className)}
        value={editValue}
        placeholder={placeholder}
        onChange={(e) => setEditValue(e.target.value)}
        onBlur={handleSave}
        onKeyDown={handleKeyDown}
        {...props}
      />
    )
  }

  return (
    <div
      className={clsx('ir-inline-text ir-inline-text-display', sizeClass, className)}
      onClick={handleStartEdit}
      onKeyDown={(e) => e.key === 'Enter' && handleStartEdit()}
      tabIndex={0}
      role="button"
      {...props}
    >
      {value ? (
        <span className="ir-inline-text-value">{value}</span>
      ) : (
        <span className="ir-inline-text-placeholder">{placeholder}</span>
      )}
      <span className="ir-inline-text-hints">
        {keyboardHint && <span className="ir-kbd-sm">{keyboardHint}</span>}
        <Pencil className="ir-inline-text-pencil" width={14} height={14} />
      </span>
    </div>
  )
})
