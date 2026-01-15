import { useState, useCallback, useRef, type KeyboardEvent, type HTMLAttributes } from 'react'
import { clsx } from 'clsx'
import { X } from 'lucide-react'

interface IrTagInputProps extends Omit<HTMLAttributes<HTMLDivElement>, 'onChange'> {
  value?: string[]
  placeholder?: string
  disabled?: boolean
  onChange?: (tags: string[]) => void
}

export function IrTagInput({
  value = [],
  placeholder = 'Add tag...',
  disabled,
  className,
  onChange,
  ...props
}: IrTagInputProps) {
  const [inputValue, setInputValue] = useState('')
  const inputRef = useRef<HTMLInputElement>(null)

  const handleAddTag = useCallback(
    (tag: string) => {
      const trimmed = tag.trim()
      if (trimmed && !value.includes(trimmed)) {
        onChange?.([...value, trimmed])
      }
      setInputValue('')
    },
    [value, onChange]
  )

  const handleRemoveTag = useCallback(
    (tag: string) => {
      onChange?.(value.filter((t) => t !== tag))
    },
    [value, onChange]
  )

  const handleKeyDown = useCallback(
    (e: KeyboardEvent<HTMLInputElement>) => {
      if (e.key === 'Enter' && inputValue) {
        e.preventDefault()
        handleAddTag(inputValue)
      } else if (e.key === 'Backspace' && !inputValue && value.length > 0) {
        handleRemoveTag(value[value.length - 1])
      }
    },
    [inputValue, value, handleAddTag, handleRemoveTag]
  )

  const handleContainerClick = useCallback(() => {
    inputRef.current?.focus()
  }, [])

  return (
    <div
      className={clsx('ir-tag-input', disabled && 'disabled', className)}
      onClick={handleContainerClick}
      onKeyDown={(e) => e.key === 'Enter' && handleContainerClick()}
      role="button"
      tabIndex={0}
      {...props}
    >
      <div className="ir-tag-input-content">
        {value.map((tag) => (
          <span key={tag} className="ir-tag-input-chip">
            <span className="ir-tag-input-chip-text">{tag}</span>
            {!disabled && (
              <button
                type="button"
                className="ir-tag-input-chip-remove"
                onClick={(e) => {
                  e.stopPropagation()
                  handleRemoveTag(tag)
                }}
                aria-label={`Remove ${tag}`}
              >
                <X width={12} height={12} />
              </button>
            )}
          </span>
        ))}
        <input
          ref={inputRef}
          type="text"
          className="ir-tag-input-field"
          value={inputValue}
          placeholder={value.length === 0 ? placeholder : ''}
          disabled={disabled}
          onChange={(e) => setInputValue(e.target.value)}
          onKeyDown={handleKeyDown}
          onBlur={() => inputValue && handleAddTag(inputValue)}
        />
      </div>
    </div>
  )
}
