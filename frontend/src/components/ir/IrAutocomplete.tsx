import {
  useState,
  useRef,
  useEffect,
  useCallback,
  type KeyboardEvent,
  type ChangeEvent,
  forwardRef,
  useImperativeHandle,
} from 'react'

export interface AutocompleteOption {
  insertText: string
  label: string
  icon?: string
  hint?: string
}

export interface AutocompleteConfig {
  trigger: string
  getOptions: (prefix: string) => AutocompleteOption[]
}

interface IrAutocompleteProps {
  value: string
  onChange: (value: string) => void
  onEnter?: () => void
  placeholder?: string
  disabled?: boolean
  configs: AutocompleteConfig[]
  className?: string
}

export interface IrAutocompleteRef {
  focus: () => void
  blur: () => void
}

/**
 * Text input with inline autocomplete triggered by special characters.
 * Supports multiple trigger configs (e.g., @ for contexts, + for projects).
 */
export const IrAutocomplete = forwardRef<IrAutocompleteRef, IrAutocompleteProps>(
  ({ value, onChange, onEnter, placeholder, disabled, configs, className }, ref) => {
    const inputRef = useRef<HTMLInputElement>(null)
    const [showDropdown, setShowDropdown] = useState(false)
    const [selectedIndex, setSelectedIndex] = useState(0)
    const [filteredOptions, setFilteredOptions] = useState<AutocompleteOption[]>([])
    const [triggerPosition, setTriggerPosition] = useState(0)
    const ignoreBlurRef = useRef(false)

    useImperativeHandle(ref, () => ({
      focus: () => inputRef.current?.focus(),
      blur: () => inputRef.current?.blur(),
    }))

    const closeDropdown = useCallback(() => {
      setShowDropdown(false)
      setSelectedIndex(0)
      setFilteredOptions([])
    }, [])

    const findTrigger = useCallback(
      (text: string, cursorPos: number) => {
        // Scan backwards from cursor to find a trigger character
        for (let i = cursorPos - 1; i >= 0; i--) {
          const c = text[i]

          // Stop at whitespace - no trigger in current word
          if (/\s/.test(c)) {
            return null
          }

          // Check for trigger characters
          const config = configs.find((cfg) => cfg.trigger === c)
          if (config) {
            // Must be at start or after whitespace
            if (i === 0 || /\s/.test(text[i - 1])) {
              const prefix = text.substring(i + 1, cursorPos).toLowerCase()
              return { trigger: c, position: i, prefix, config }
            }
          }
        }

        return null
      },
      [configs]
    )

    const detectTrigger = useCallback(
      (text: string) => {
        if (!text) {
          closeDropdown()
          return
        }

        const cursorPos = inputRef.current?.selectionStart ?? text.length
        const triggerInfo = findTrigger(text, cursorPos)

        if (triggerInfo) {
          const options = triggerInfo.config.getOptions(triggerInfo.prefix)

          if (options.length > 0) {
            setTriggerPosition(triggerInfo.position)
            setFilteredOptions(options)
            setShowDropdown(true)
            setSelectedIndex(0)
          } else {
            closeDropdown()
          }
        } else {
          closeDropdown()
        }
      },
      [findTrigger, closeDropdown]
    )

    const handleInput = useCallback(
      (e: ChangeEvent<HTMLInputElement>) => {
        const newValue = e.target.value
        onChange(newValue)
        // Defer trigger detection to after React has updated
        setTimeout(() => detectTrigger(newValue), 0)
      },
      [onChange, detectTrigger]
    )

    const selectOption = useCallback(
      (option: AutocompleteOption) => {
        if (!value) return

        const cursorPos = inputRef.current?.selectionStart ?? value.length

        // Replace trigger + prefix with selected value
        const beforeTrigger = value.substring(0, triggerPosition)
        const afterCursor = cursorPos < value.length ? value.substring(cursorPos) : ''

        // Build new value: text before trigger + selected token + text after cursor
        let newValue = beforeTrigger + option.insertText
        if (!afterCursor.startsWith(' ') && afterCursor.length > 0) {
          newValue += ' '
        }
        newValue += afterCursor.trimStart()
        newValue = newValue.trim()

        onChange(newValue)
        closeDropdown()

        // Refocus input
        setTimeout(() => inputRef.current?.focus(), 0)
      },
      [value, triggerPosition, onChange, closeDropdown]
    )

    const handleKeyDown = useCallback(
      (e: KeyboardEvent<HTMLInputElement>) => {
        if (!showDropdown) {
          if (e.key === 'Enter' && onEnter) {
            e.preventDefault()
            onEnter()
          }
          return
        }

        switch (e.key) {
          case 'ArrowDown':
            e.preventDefault()
            setSelectedIndex((prev) => (prev + 1) % filteredOptions.length)
            break

          case 'ArrowUp':
            e.preventDefault()
            setSelectedIndex((prev) => (prev - 1 + filteredOptions.length) % filteredOptions.length)
            break

          case 'Tab':
          case 'Enter':
            e.preventDefault()
            if (selectedIndex >= 0 && selectedIndex < filteredOptions.length) {
              ignoreBlurRef.current = true
              selectOption(filteredOptions[selectedIndex])
            }
            break

          case 'Escape':
            e.preventDefault()
            closeDropdown()
            break
        }
      },
      [showDropdown, onEnter, filteredOptions, selectedIndex, selectOption, closeDropdown]
    )

    const handleBlur = useCallback(() => {
      if (ignoreBlurRef.current) {
        ignoreBlurRef.current = false
        return
      }

      // Delay to allow click on dropdown item
      setTimeout(() => {
        closeDropdown()
      }, 150)
    }, [closeDropdown])

    const handleItemClick = useCallback(
      (option: AutocompleteOption) => {
        ignoreBlurRef.current = true
        selectOption(option)
      },
      [selectOption]
    )

    // Close dropdown on outside click
    useEffect(() => {
      if (!showDropdown) return

      const handleClickOutside = (e: MouseEvent) => {
        const target = e.target as Node
        const wrapper = inputRef.current?.closest('.ir-autocomplete-wrapper')
        if (wrapper && !wrapper.contains(target)) {
          closeDropdown()
        }
      }

      document.addEventListener('mousedown', handleClickOutside)
      return () => document.removeEventListener('mousedown', handleClickOutside)
    }, [showDropdown, closeDropdown])

    return (
      <div className={`ir-autocomplete-wrapper ${className ?? ''}`}>
        <input
          ref={inputRef}
          type="text"
          className="ir-input"
          value={value}
          placeholder={placeholder}
          disabled={disabled}
          onChange={handleInput}
          onKeyDown={handleKeyDown}
          onBlur={handleBlur}
        />

        {showDropdown && filteredOptions.length > 0 && (
          <div className="ir-autocomplete-dropdown" role="listbox">
            {filteredOptions.map((option, index) => (
              <div
                key={option.insertText}
                className={`ir-autocomplete-item ${index === selectedIndex ? 'ir-autocomplete-item-selected' : ''}`}
                onClick={() => handleItemClick(option)}
                onKeyDown={(e) => e.key === 'Enter' && handleItemClick(option)}
                onMouseEnter={() => setSelectedIndex(index)}
                role="option"
                aria-selected={index === selectedIndex}
                tabIndex={-1}
              >
                {option.icon && <span className="ir-autocomplete-icon">{option.icon}</span>}
                <span className="ir-autocomplete-label">{option.label}</span>
                {option.hint && <span className="ir-autocomplete-hint">{option.hint}</span>}
              </div>
            ))}
          </div>
        )}
      </div>
    )
  }
)

IrAutocomplete.displayName = 'IrAutocomplete'

export default IrAutocomplete
