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
      className={clsx(
        'ir-tag-input flex flex-wrap items-center gap-1.5 p-2 bg-ir-surface border border-ir-border rounded-md min-h-[42px] cursor-text',
        disabled && 'opacity-50 cursor-not-allowed',
        className
      )}
      onClick={handleContainerClick}
      {...props}
    >
      {value.map((tag) => (
        <span
          key={tag}
          className="flex items-center gap-1 px-2 py-0.5 bg-ir-surface-raised text-ir-text text-sm rounded"
        >
          {tag}
          {!disabled && (
            <button
              type="button"
              className="text-ir-text-muted hover:text-ir-text p-0.5"
              onClick={(e) => {
                e.stopPropagation()
                handleRemoveTag(tag)
              }}
              aria-label={`Remove ${tag}`}
            >
              <X className="w-3 h-3" />
            </button>
          )}
        </span>
      ))}
      <input
        ref={inputRef}
        type="text"
        className="flex-1 min-w-[100px] bg-transparent border-none outline-none text-sm text-ir-text placeholder:text-ir-text-muted"
        value={inputValue}
        placeholder={value.length === 0 ? placeholder : ''}
        disabled={disabled}
        onChange={(e) => setInputValue(e.target.value)}
        onKeyDown={handleKeyDown}
        onBlur={() => inputValue && handleAddTag(inputValue)}
      />
    </div>
  )
}
