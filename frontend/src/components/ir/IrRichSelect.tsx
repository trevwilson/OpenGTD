import {
  useState,
  useCallback,
  useRef,
  useEffect,
  useMemo,
  type HTMLAttributes,
  type ReactNode,
} from 'react'
import { clsx } from 'clsx'
import { ChevronDown, Search, Check } from 'lucide-react'

export interface IrRichSelectOption<T = string> {
  value: T
  label: string
  description?: string
  icon?: ReactNode
}

interface IrRichSelectProps<T = string> extends Omit<HTMLAttributes<HTMLDivElement>, 'onChange'> {
  value?: T
  options: IrRichSelectOption<T>[]
  placeholder?: string
  searchable?: boolean
  disabled?: boolean
  onChange?: (value: T) => void
  renderOption?: (option: IrRichSelectOption<T>) => ReactNode
}

export function IrRichSelect<T = string>({
  value,
  options,
  placeholder = 'Select...',
  searchable = true,
  disabled,
  className,
  onChange,
  renderOption,
  ...props
}: IrRichSelectProps<T>) {
  const [isOpen, setIsOpen] = useState(false)
  const [search, setSearch] = useState('')
  const containerRef = useRef<HTMLDivElement>(null)
  const searchRef = useRef<HTMLInputElement>(null)

  const selectedOption = options.find((opt) => opt.value === value)

  const filteredOptions = useMemo(() => {
    if (!search) return options
    const lower = search.toLowerCase()
    return options.filter(
      (opt) =>
        opt.label.toLowerCase().includes(lower) ||
        opt.description?.toLowerCase().includes(lower)
    )
  }, [options, search])

  useEffect(() => {
    if (!isOpen) {
      setSearch('')
      return
    }

    const handleClickOutside = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        setIsOpen(false)
      }
    }

    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [isOpen])

  useEffect(() => {
    if (isOpen && searchable && searchRef.current) {
      searchRef.current.focus()
    }
  }, [isOpen, searchable])

  const handleSelect = useCallback(
    (option: IrRichSelectOption<T>) => {
      onChange?.(option.value)
      setIsOpen(false)
    },
    [onChange]
  )

  const defaultRenderOption = useCallback(
    (option: IrRichSelectOption<T>) => (
      <div className="ir-rich-select-option-content">
        {option.icon}
        <div className="ir-rich-select-option-text">
          <span className="ir-rich-select-option-label">{option.label}</span>
          {option.description && (
            <span className="ir-rich-select-option-desc">{option.description}</span>
          )}
        </div>
      </div>
    ),
    []
  )

  return (
    <div
      ref={containerRef}
      className={clsx('ir-rich-select', isOpen && 'ir-rich-select-open', className)}
      {...props}
    >
      <button
        type="button"
        className={clsx('ir-rich-select-trigger', disabled && 'disabled')}
        onClick={() => !disabled && setIsOpen(!isOpen)}
        disabled={disabled}
      >
        {selectedOption ? (
          <span className="ir-rich-select-value">{selectedOption.label}</span>
        ) : (
          <span className="ir-rich-select-placeholder">{placeholder}</span>
        )}
        <ChevronDown className="ir-rich-select-arrow" />
      </button>

      {isOpen && (
        <div className="ir-rich-select-dropdown">
          {searchable && (
            <div className="ir-rich-select-search">
              <div className="ir-rich-select-search-wrapper">
                <Search className="ir-rich-select-search-icon" />
                <input
                  ref={searchRef}
                  type="text"
                  className="ir-rich-select-search-input"
                  placeholder="Search..."
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                />
              </div>
            </div>
          )}

          <div className="ir-rich-select-options">
            {filteredOptions.length === 0 ? (
              <div className="ir-rich-select-empty">
                No options found
              </div>
            ) : (
              filteredOptions.map((option) => {
                const isSelected = option.value === value
                return (
                  <button
                    key={String(option.value)}
                    type="button"
                    className={clsx(
                      'ir-rich-select-option',
                      isSelected && 'selected'
                    )}
                    onClick={() => handleSelect(option)}
                  >
                    {renderOption ? renderOption(option) : defaultRenderOption(option)}
                    {isSelected && <Check className="ir-rich-select-check" />}
                  </button>
                )
              })
            )}
          </div>
        </div>
      )}
    </div>
  )
}
