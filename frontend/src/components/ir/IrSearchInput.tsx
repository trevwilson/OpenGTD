import { type InputHTMLAttributes, forwardRef, useCallback } from 'react'
import { clsx } from 'clsx'
import { Search, X } from 'lucide-react'

interface IrSearchInputProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'onChange'> {
  value?: string
  onChange?: (value: string) => void
  onClear?: () => void
}

export const IrSearchInput = forwardRef<HTMLInputElement, IrSearchInputProps>(
  ({ className, value, onChange, onClear, ...props }, ref) => {
    const handleChange = useCallback(
      (e: React.ChangeEvent<HTMLInputElement>) => {
        onChange?.(e.target.value)
      },
      [onChange]
    )

    const handleClear = useCallback(() => {
      onChange?.('')
      onClear?.()
    }, [onChange, onClear])

    return (
      <div className={clsx('ir-search-input', className)}>
        <div className="ir-search-input-wrapper">
          <Search className="ir-search-icon" width={16} height={16} />
          <input
            ref={ref}
            type="text"
            className="ir-input ir-search-field"
            value={value}
            onChange={handleChange}
            {...props}
          />
          {value && (
            <button
              type="button"
              className="ir-search-clear"
              onClick={handleClear}
              aria-label="Clear search"
            >
              <X width={14} height={14} />
            </button>
          )}
        </div>
      </div>
    )
  }
)

IrSearchInput.displayName = 'IrSearchInput'
