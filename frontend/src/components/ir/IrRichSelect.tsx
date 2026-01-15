import {
  useState,
  useCallback,
  useRef,
  useEffect,
  useMemo,
  useImperativeHandle,
  forwardRef,
  type HTMLAttributes,
  type ReactNode,
  type Ref,
} from 'react'
import { clsx } from 'clsx'
import { ChevronDown, Search, Check } from 'lucide-react'

export interface IrRichSelectOption<T = string> {
  value: T
  label: string
  description?: string
  icon?: ReactNode
}

export interface IrRichSelectHandle {
  toggle: () => void
  open: () => void
  close: () => void
}

interface IrRichSelectProps<T = string> extends Omit<HTMLAttributes<HTMLDivElement>, 'onChange'> {
  value?: T | null
  options: IrRichSelectOption<T>[]
  placeholder?: string
  searchable?: boolean
  disabled?: boolean
  /** Whether to show a null/none option at the top of the list */
  allowNull?: boolean
  /** Text to show for the null option (default: "(None)") */
  nullOptionText?: string
  onChange?: (value: T | null) => void
  /** Custom renderer for options in the dropdown */
  renderOption?: (option: IrRichSelectOption<T>, isSelected: boolean) => ReactNode
  /** Custom renderer for the selected value in the trigger button */
  renderSelected?: (option: IrRichSelectOption<T>) => ReactNode
  /** Called when dropdown opens */
  onOpen?: () => void
  /** Called when dropdown closes */
  onClose?: () => void
}

function IrRichSelectInner<T = string>(
  {
    value,
    options,
    placeholder = 'Select...',
    searchable = true,
    disabled,
    allowNull = true,
    nullOptionText = '(None)',
    className,
    onChange,
    renderOption,
    renderSelected,
    onOpen,
    onClose,
    ...props
  }: IrRichSelectProps<T>,
  ref: Ref<IrRichSelectHandle>
) {
  const [isOpen, setIsOpen] = useState(false)
  const [search, setSearch] = useState('')
  const [highlightedIndex, setHighlightedIndex] = useState<number>(-1)
  const [shouldFlipUp, setShouldFlipUp] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)
  const searchRef = useRef<HTMLInputElement>(null)
  const optionsRef = useRef<HTMLDivElement>(null)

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

  // Min index is -1 if allowNull (for the null option), otherwise 0
  const minIndex = allowNull ? -1 : 0
  const maxIndex = filteredOptions.length - 1

  const openDropdown = useCallback(() => {
    if (disabled || isOpen) return

    // Check if dropdown should flip up (near bottom of viewport)
    if (containerRef.current) {
      const rect = containerRef.current.getBoundingClientRect()
      const spaceBelow = window.innerHeight - rect.bottom
      const dropdownHeight = 300 // Approximate max height
      setShouldFlipUp(spaceBelow < dropdownHeight && rect.top > dropdownHeight)
    }

    setIsOpen(true)
    setSearch('')

    // Set initial highlight to current selection or first item
    if (value !== null && value !== undefined) {
      const selectedIndex = filteredOptions.findIndex((opt) => opt.value === value)
      setHighlightedIndex(selectedIndex >= 0 ? selectedIndex : minIndex)
    } else {
      setHighlightedIndex(minIndex)
    }

    onOpen?.()
  }, [disabled, isOpen, value, filteredOptions, minIndex, onOpen])

  const closeDropdown = useCallback(() => {
    if (!isOpen) return
    setIsOpen(false)
    setSearch('')
    setHighlightedIndex(minIndex)
    setShouldFlipUp(false)
    onClose?.()
  }, [isOpen, minIndex, onClose])

  const toggleDropdown = useCallback(() => {
    if (isOpen) {
      closeDropdown()
    } else {
      openDropdown()
    }
  }, [isOpen, openDropdown, closeDropdown])

  // Expose methods via ref for keyboard shortcuts
  useImperativeHandle(ref, () => ({
    toggle: toggleDropdown,
    open: openDropdown,
    close: closeDropdown,
  }), [toggleDropdown, openDropdown, closeDropdown])

  // Close on click outside
  useEffect(() => {
    if (!isOpen) return

    const handleClickOutside = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        closeDropdown()
      }
    }

    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [isOpen, closeDropdown])

  // Focus search input when dropdown opens
  useEffect(() => {
    if (isOpen && searchable && searchRef.current) {
      searchRef.current.focus()
    }
  }, [isOpen, searchable])

  // Scroll highlighted option into view
  useEffect(() => {
    if (!isOpen || !optionsRef.current) return

    const highlightedEl = optionsRef.current.querySelector('.highlighted')
    if (highlightedEl) {
      highlightedEl.scrollIntoView({ block: 'nearest' })
    }
  }, [isOpen, highlightedIndex])

  const handleSelect = useCallback(
    (optionValue: T | null) => {
      onChange?.(optionValue)
      closeDropdown()
    },
    [onChange, closeDropdown]
  )

  const selectHighlighted = useCallback(() => {
    if (highlightedIndex === -1 && allowNull) {
      handleSelect(null)
    } else if (highlightedIndex >= 0 && highlightedIndex < filteredOptions.length) {
      handleSelect(filteredOptions[highlightedIndex].value)
    } else {
      closeDropdown()
    }
  }, [highlightedIndex, allowNull, filteredOptions, handleSelect, closeDropdown])

  const handleKeyDown = useCallback(
    (e: React.KeyboardEvent) => {
      if (!isOpen) {
        // Open on arrow keys, Enter, or Space
        if (['ArrowDown', 'ArrowUp', 'Enter', ' '].includes(e.key)) {
          e.preventDefault()
          openDropdown()
        }
        return
      }

      switch (e.key) {
        case 'ArrowDown':
          e.preventDefault()
          setHighlightedIndex((i) => (i >= maxIndex ? minIndex : i + 1))
          break
        case 'ArrowUp':
          e.preventDefault()
          setHighlightedIndex((i) => (i <= minIndex ? maxIndex : i - 1))
          break
        case 'Home':
          e.preventDefault()
          setHighlightedIndex(minIndex)
          break
        case 'End':
          e.preventDefault()
          setHighlightedIndex(maxIndex)
          break
        case 'Enter':
        case 'Tab':
          e.preventDefault()
          selectHighlighted()
          break
        case 'Escape':
          e.preventDefault()
          closeDropdown()
          break
      }
    },
    [isOpen, openDropdown, closeDropdown, selectHighlighted, minIndex, maxIndex]
  )

  const handleSearchInput = useCallback((e: React.ChangeEvent<HTMLInputElement>) => {
    setSearch(e.target.value)
    // When filtering, select first match so Enter immediately selects it
    setHighlightedIndex(0)
  }, [])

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
      onKeyDown={handleKeyDown}
      role="presentation"
      {...props}
    >
      <button
        type="button"
        className={clsx('ir-rich-select-trigger', disabled && 'disabled')}
        onClick={toggleDropdown}
        disabled={disabled}
        aria-haspopup="listbox"
        aria-expanded={isOpen}
      >
        {selectedOption ? (
          <span className="ir-rich-select-value">
            {renderSelected ? renderSelected(selectedOption) : selectedOption.label}
          </span>
        ) : (
          <span className="ir-rich-select-placeholder">{placeholder}</span>
        )}
        <ChevronDown className="ir-rich-select-arrow" />
      </button>

      {isOpen && (
        <>
          <div className={clsx('ir-rich-select-dropdown', shouldFlipUp && 'ir-rich-select-dropdown--flip-up')}>
            {searchable && (
              <div className="ir-rich-select-search">
                <div className="ir-rich-select-search-wrapper">
                  <Search className="ir-rich-select-search-icon" />
                  <input
                    ref={searchRef}
                    type="text"
                    className="ir-rich-select-search-input"
                    placeholder="Type to filter..."
                    value={search}
                    onChange={handleSearchInput}
                    aria-label="Filter options"
                  />
                </div>
              </div>
            )}

            <div className="ir-rich-select-options" role="listbox" ref={optionsRef}>
              {allowNull && (
                <button
                  type="button"
                  className={clsx(
                    'ir-rich-select-option',
                    highlightedIndex === -1 && 'highlighted',
                    value === null && 'selected'
                  )}
                  role="option"
                  aria-selected={value === null}
                  onClick={() => handleSelect(null)}
                  onMouseEnter={() => setHighlightedIndex(-1)}
                >
                  <span className="ir-text-muted">{nullOptionText}</span>
                </button>
              )}

              {filteredOptions.length === 0 ? (
                <div className="ir-rich-select-empty">
                  <span className="ir-text-muted">No options found</span>
                </div>
              ) : (
                filteredOptions.map((option, index) => {
                  const isSelected = option.value === value
                  const isHighlighted = highlightedIndex === index
                  return (
                    <button
                      key={String(option.value)}
                      type="button"
                      className={clsx(
                        'ir-rich-select-option',
                        isHighlighted && 'highlighted',
                        isSelected && 'selected'
                      )}
                      role="option"
                      aria-selected={isSelected}
                      onClick={() => handleSelect(option.value)}
                      onMouseEnter={() => setHighlightedIndex(index)}
                    >
                      {renderOption ? renderOption(option, isSelected) : defaultRenderOption(option)}
                      {isSelected && <Check className="ir-rich-select-check" />}
                    </button>
                  )
                })
              )}
            </div>
          </div>
          <div
            className="ir-rich-select-backdrop"
            onClick={closeDropdown}
            role="presentation"
          />
        </>
      )}
    </div>
  )
}

// Export with forwardRef - use type assertion to preserve generic type parameter
export const IrRichSelect = forwardRef(IrRichSelectInner) as <T = string>(
  props: IrRichSelectProps<T> & { ref?: Ref<IrRichSelectHandle> }
) => ReturnType<typeof IrRichSelectInner>
