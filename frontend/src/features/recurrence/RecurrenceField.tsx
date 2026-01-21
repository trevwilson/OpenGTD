import { useRef, useEffect, forwardRef, useImperativeHandle } from 'react'
import { IrInput } from '@/components/ir/IrInput'
import { parseRecurrence, formatRecurrence, type ParsedRecurrence } from './RecurrenceParser'

export interface RecurrenceFieldHandle {
  focus: () => void
}

interface RecurrenceFieldProps {
  enabled: boolean
  onEnabledChange: (enabled: boolean) => void
  input: string
  onInputChange: (input: string) => void
  pattern: ParsedRecurrence | null
  onPatternChange: (pattern: ParsedRecurrence | null) => void
  label?: string
  shortcut?: string
}

/**
 * A collapsible recurrence field with natural language input.
 * Used in action creation forms.
 */
export const RecurrenceField = forwardRef<RecurrenceFieldHandle, RecurrenceFieldProps>(
  function RecurrenceField(
    {
      enabled,
      onEnabledChange,
      input,
      onInputChange,
      pattern,
      onPatternChange,
      label = 'Repeat',
      shortcut,
    },
    ref
  ) {
    const inputRef = useRef<HTMLInputElement>(null)

    useImperativeHandle(ref, () => ({
      focus: () => inputRef.current?.focus(),
    }))

    // Focus input when enabled
    useEffect(() => {
      if (enabled) {
        setTimeout(() => inputRef.current?.focus(), 0)
      }
    }, [enabled])

    const handleInputChange = (value: string) => {
      onInputChange(value)
      const parsed = parseRecurrence(value)
      onPatternChange(parsed)
    }

    const handleCancel = () => {
      onEnabledChange(false)
      onInputChange('')
      onPatternChange(null)
    }

    return (
      <div className="ir-filter-group">
        <label className="ir-filter-label">
          {label}
          {shortcut && <span className="ir-kbd-sm">{shortcut}</span>}
        </label>
        {enabled ? (
          <div className="ir-recurrence-expanded">
            <div className="ir-recurrence-input-row">
              <IrInput
                ref={inputRef}
                value={input}
                onChange={handleInputChange}
                placeholder='e.g., "every week", "daily"'
              />
              <button
                type="button"
                className="ir-recurrence-cancel"
                onClick={handleCancel}
                aria-label="Cancel"
              >
                &times;
              </button>
            </div>
            {pattern && (
              <span className="ir-recurrence-badge">
                {formatRecurrence(pattern)}
              </span>
            )}
            {input && !pattern && (
              <span className="ir-recurrence-badge ir-recurrence-badge-warning">
                Pattern not recognized
              </span>
            )}
          </div>
        ) : (
          <button
            type="button"
            className="ir-recurrence-trigger"
            onClick={() => onEnabledChange(true)}
          >
            <span className="ir-text-muted">None</span>
          </button>
        )}
      </div>
    )
  }
)
