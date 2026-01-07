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
      <div className="flex items-center gap-2">
        {option.icon}
        <div className="flex flex-col">
          <span className="text-ir-text">{option.label}</span>
          {option.description && (
            <span className="text-xs text-ir-text-muted">{option.description}</span>
          )}
        </div>
      </div>
    ),
    []
  )

  return (
    <div ref={containerRef} className={clsx('ir-rich-select relative', className)} {...props}>
      <button
        type="button"
        className={clsx(
          'w-full flex items-center justify-between gap-2 px-3 py-2 bg-ir-surface border border-ir-border rounded-md text-left transition-colors',
          !disabled && 'hover:border-ir-border-strong',
          isOpen && 'border-ir-accent',
          disabled && 'opacity-50 cursor-not-allowed'
        )}
        onClick={() => !disabled && setIsOpen(!isOpen)}
        disabled={disabled}
      >
        {selectedOption ? (
          <span className="text-ir-text truncate">{selectedOption.label}</span>
        ) : (
          <span className="text-ir-text-muted">{placeholder}</span>
        )}
        <ChevronDown
          className={clsx('w-4 h-4 text-ir-text-muted transition-transform', isOpen && 'rotate-180')}
        />
      </button>

      {isOpen && (
        <div className="absolute z-50 w-full mt-1 bg-ir-surface border border-ir-border rounded-lg shadow-lg overflow-hidden">
          {searchable && (
            <div className="p-2 border-b border-ir-border">
              <div className="relative">
                <Search className="absolute left-2.5 top-1/2 -translate-y-1/2 w-4 h-4 text-ir-text-muted" />
                <input
                  ref={searchRef}
                  type="text"
                  className="w-full pl-8 pr-3 py-2 bg-ir-surface-raised border border-ir-border rounded-md text-sm text-ir-text placeholder:text-ir-text-muted outline-none focus:border-ir-accent"
                  placeholder="Search..."
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                />
              </div>
            </div>
          )}

          <div className="max-h-60 overflow-y-auto p-1">
            {filteredOptions.length === 0 ? (
              <div className="px-3 py-4 text-center text-sm text-ir-text-muted">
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
                      'w-full flex items-center justify-between gap-2 px-3 py-2 rounded-md text-left transition-colors',
                      isSelected
                        ? 'bg-ir-accent-muted'
                        : 'hover:bg-ir-surface-hover'
                    )}
                    onClick={() => handleSelect(option)}
                  >
                    {renderOption ? renderOption(option) : defaultRenderOption(option)}
                    {isSelected && <Check className="w-4 h-4 text-ir-accent flex-shrink-0" />}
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
