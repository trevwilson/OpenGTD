import { useState, useCallback, useRef, useEffect, useImperativeHandle, forwardRef, type HTMLAttributes, type KeyboardEvent, type Ref } from 'react'
import { clsx } from 'clsx'
import { ChevronLeft, ChevronRight, X } from 'lucide-react'

export type IrDatePickerMode = 'input' | 'tag'

export interface DatePreset {
  label: string
  getDate: () => Date
}

// Default presets matching Blazor
export const defaultPresets: DatePreset[] = [
  { label: 'Today', getDate: () => new Date() },
  { label: 'Tomorrow', getDate: () => { const d = new Date(); d.setDate(d.getDate() + 1); return d } },
  { label: 'Next Monday', getDate: () => getNextWeekday(1) },
  { label: 'In 1 week', getDate: () => { const d = new Date(); d.setDate(d.getDate() + 7); return d } },
  { label: 'In 1 month', getDate: () => { const d = new Date(); d.setMonth(d.getMonth() + 1); return d } },
]

// Preset factories for custom presets
export const DatePresets = {
  today: (): DatePreset => ({ label: 'Today', getDate: () => new Date() }),
  tomorrow: (): DatePreset => ({ label: 'Tomorrow', getDate: () => { const d = new Date(); d.setDate(d.getDate() + 1); return d } }),
  nextMonday: (): DatePreset => ({ label: 'Next Monday', getDate: () => getNextWeekday(1) }),
  endOfWeek: (): DatePreset => ({ label: 'End of week', getDate: () => getNextWeekday(0) }),
  daysFromNow: (days: number, label?: string): DatePreset => ({
    label: label ?? `In ${days} days`,
    getDate: () => { const d = new Date(); d.setDate(d.getDate() + days); return d }
  }),
  weeksFromNow: (weeks: number, label?: string): DatePreset => ({
    label: label ?? `In ${weeks} week${weeks === 1 ? '' : 's'}`,
    getDate: () => { const d = new Date(); d.setDate(d.getDate() + weeks * 7); return d }
  }),
  monthsFromNow: (months: number, label?: string): DatePreset => ({
    label: label ?? `In ${months} month${months === 1 ? '' : 's'}`,
    getDate: () => { const d = new Date(); d.setMonth(d.getMonth() + months); return d }
  }),
}

function getNextWeekday(dayOfWeek: number): Date {
  const today = new Date()
  const currentDay = today.getDay()
  let daysUntil = (dayOfWeek - currentDay + 7) % 7
  if (daysUntil === 0) daysUntil = 7
  const result = new Date()
  result.setDate(today.getDate() + daysUntil)
  return result
}

export interface IrDatePickerHandle {
  toggle: () => void
  open: () => void
  close: () => void
}

interface IrDatePickerProps extends Omit<HTMLAttributes<HTMLDivElement>, 'onChange'> {
  value?: Date | null
  mode?: IrDatePickerMode
  label?: string
  placeholder?: string
  disabled?: boolean
  readOnly?: boolean
  presets?: DatePreset[]
  onChange?: (date: Date | null) => void
}

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
const MONTHS_FULL = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']
const WEEKDAYS = ['Su', 'Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa']

// Smart date formatting like Blazor
function formatDateSmart(date: Date): string {
  const today = new Date()
  today.setHours(0, 0, 0, 0)
  const targetDate = new Date(date)
  targetDate.setHours(0, 0, 0, 0)

  const diffDays = Math.round((targetDate.getTime() - today.getTime()) / (1000 * 60 * 60 * 24))

  if (diffDays === 0) return 'Today'
  if (diffDays === 1) return 'Tomorrow'
  if (diffDays === -1) return 'Yesterday'
  if (diffDays > 1 && diffDays <= 7) {
    return date.toLocaleDateString('en-US', { weekday: 'long' })
  }
  if (date.getFullYear() === today.getFullYear()) {
    return date.toLocaleDateString('en-US', { month: 'short', day: 'numeric' })
  }
  return date.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })
}

// Flexible date parser supporting multiple formats
function parseDate(input: string): Date | null {
  if (!input || !input.trim()) return null
  input = input.trim()

  // ISO format: YYYY-MM-DD
  let match = input.match(/^(\d{4})-(\d{1,2})-(\d{1,2})$/)
  if (match) {
    const [, year, month, day] = match
    return createDateIfValid(parseInt(year), parseInt(month), parseInt(day))
  }

  // M/D/YYYY or M-D-YYYY
  match = input.match(/^(\d{1,2})[/-](\d{1,2})[/-](\d{2,4})$/)
  if (match) {
    const [, month, day, yearStr] = match
    let year = parseInt(yearStr)
    if (yearStr.length === 2) year = 2000 + year
    return createDateIfValid(year, parseInt(month), parseInt(day))
  }

  // M/D or M-D (no year - use smart year)
  match = input.match(/^(\d{1,2})[/-](\d{1,2})$/)
  if (match) {
    const [, month, day] = match
    return createDateWithSmartYear(parseInt(month), parseInt(day))
  }

  // Month name formats: "Jan 15", "January 15"
  match = input.match(/^([a-zA-Z]+)\s+(\d{1,2})$/)
  if (match) {
    const [, monthName, day] = match
    const month = parseMonthName(monthName)
    if (month !== null) {
      return createDateWithSmartYear(month, parseInt(day))
    }
  }

  // Day Month: "15 Jan", "15 January"
  match = input.match(/^(\d{1,2})\s+([a-zA-Z]+)$/)
  if (match) {
    const [, day, monthName] = match
    const month = parseMonthName(monthName)
    if (month !== null) {
      return createDateWithSmartYear(month, parseInt(day))
    }
  }

  return null
}

function parseMonthName(name: string): number | null {
  const lower = name.toLowerCase()
  const index = MONTHS.findIndex(m => m.toLowerCase() === lower)
  if (index !== -1) return index + 1
  const fullIndex = MONTHS_FULL.findIndex(m => m.toLowerCase() === lower)
  if (fullIndex !== -1) return fullIndex + 1
  // Partial match
  const partialIndex = MONTHS_FULL.findIndex(m => m.toLowerCase().startsWith(lower))
  if (partialIndex !== -1) return partialIndex + 1
  return null
}

function createDateIfValid(year: number, month: number, day: number): Date | null {
  if (month < 1 || month > 12) return null
  if (day < 1) return null
  const daysInMonth = new Date(year, month, 0).getDate()
  if (day > daysInMonth) return null
  return new Date(year, month - 1, day)
}

function createDateWithSmartYear(month: number, day: number): Date | null {
  const today = new Date()
  const thisYear = today.getFullYear()
  const dateThisYear = createDateIfValid(thisYear, month, day)
  if (!dateThisYear) return null

  // If date is in the past, use next year
  if (dateThisYear < today) {
    return createDateIfValid(thisYear + 1, month, day)
  }
  return dateThisYear
}

function getDaysInMonth(year: number, month: number): Date[] {
  const days: Date[] = []
  const firstDay = new Date(year, month, 1)
  const lastDay = new Date(year, month + 1, 0)

  const startDayOfWeek = firstDay.getDay()
  for (let i = startDayOfWeek - 1; i >= 0; i--) {
    days.push(new Date(year, month, -i))
  }

  for (let d = 1; d <= lastDay.getDate(); d++) {
    days.push(new Date(year, month, d))
  }

  const remainingDays = 42 - days.length
  for (let i = 1; i <= remainingDays; i++) {
    days.push(new Date(year, month + 1, i))
  }

  return days
}

function isSameDay(a: Date, b: Date): boolean {
  return (
    a.getFullYear() === b.getFullYear() &&
    a.getMonth() === b.getMonth() &&
    a.getDate() === b.getDate()
  )
}

export const IrDatePicker = forwardRef(function IrDatePicker(
  {
    value,
    mode = 'input',
    label,
    placeholder = 'Select date...',
    disabled,
    readOnly,
    presets = defaultPresets,
    className,
    onChange,
    ...props
  }: IrDatePickerProps,
  ref: Ref<IrDatePickerHandle>
) {
  const [isOpen, setIsOpen] = useState(false)
  const [viewDate, setViewDate] = useState(value || new Date())
  const [showMonthSelector, setShowMonthSelector] = useState(false)
  const [searchText, setSearchText] = useState('')
  const [highlightedDate, setHighlightedDate] = useState<Date | null>(value || null)
  const [highlightedPresetIndex, setHighlightedPresetIndex] = useState(-1)
  const containerRef = useRef<HTMLDivElement>(null)
  const inputRef = useRef<HTMLInputElement>(null)

  const today = new Date()
  const days = getDaysInMonth(viewDate.getFullYear(), viewDate.getMonth())

  // Filter presets based on search text
  const filteredPresets = searchText
    ? presets.filter(p => p.label.toLowerCase().includes(searchText.toLowerCase()))
    : presets

  // Check if search text parses as a date (hide presets if so)
  const parsedSearchDate = parseDate(searchText)
  const showPresets = !parsedSearchDate && filteredPresets.length > 0

  useEffect(() => {
    if (value) {
      setViewDate(value)
      setHighlightedDate(value)
    }
  }, [value])

  useEffect(() => {
    if (isOpen && inputRef.current) {
      inputRef.current.focus()
    }
  }, [isOpen])

  useEffect(() => {
    if (!isOpen) return

    const handleClickOutside = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        closePicker()
      }
    }

    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [isOpen])

  const openPicker = useCallback(() => {
    if (readOnly || disabled) return
    setIsOpen(true)
    setSearchText('')
    setShowMonthSelector(false)
    setHighlightedPresetIndex(-1)
    setHighlightedDate(value || null)
    setViewDate(value || new Date())
  }, [value, readOnly, disabled])

  const closePicker = useCallback(() => {
    setIsOpen(false)
    setSearchText('')
    setShowMonthSelector(false)
  }, [])

  const togglePicker = useCallback(() => {
    if (isOpen) {
      closePicker()
    } else {
      openPicker()
    }
  }, [isOpen, openPicker, closePicker])

  // Expose methods via ref for keyboard shortcuts
  useImperativeHandle(ref, () => ({
    toggle: togglePicker,
    open: openPicker,
    close: closePicker,
  }), [togglePicker, openPicker, closePicker])

  const handleSelectDate = useCallback(
    (date: Date | null) => {
      onChange?.(date)
      closePicker()
    },
    [onChange, closePicker]
  )

  const handlePreset = useCallback(
    (preset: DatePreset) => {
      handleSelectDate(preset.getDate())
    },
    [handleSelectDate]
  )

  const handleClear = useCallback(
    (e: React.MouseEvent) => {
      e.stopPropagation()
      onChange?.(null)
    },
    [onChange]
  )

  const handleSearchInput = useCallback((e: React.ChangeEvent<HTMLInputElement>) => {
    const text = e.target.value
    setSearchText(text)

    const parsed = parseDate(text)
    if (parsed) {
      setHighlightedDate(parsed)
      setHighlightedPresetIndex(-1)
      setViewDate(new Date(parsed.getFullYear(), parsed.getMonth(), 1))
    } else {
      setHighlightedDate(value || null)
      // Auto-highlight first filtered preset when typing
      const filtered = presets.filter(p => p.label.toLowerCase().includes(text.toLowerCase()))
      setHighlightedPresetIndex(filtered.length > 0 && text ? 0 : -1)
    }
  }, [value, presets])

  const handleKeyDown = useCallback((e: KeyboardEvent<HTMLInputElement>) => {
    switch (e.key) {
      case 'Escape':
        closePicker()
        break
      case 'Enter':
        e.preventDefault()
        // Priority: highlighted preset > parsed date > empty clears > highlighted calendar date
        if (highlightedPresetIndex >= 0 && highlightedPresetIndex < filteredPresets.length) {
          handlePreset(filteredPresets[highlightedPresetIndex])
        } else if (parsedSearchDate) {
          handleSelectDate(parsedSearchDate)
        } else if (!searchText) {
          handleSelectDate(null)
        } else if (highlightedDate) {
          handleSelectDate(highlightedDate)
        }
        break
      case 'ArrowDown':
        e.preventDefault()
        if (showPresets) {
          setHighlightedPresetIndex(prev =>
            prev >= filteredPresets.length - 1 ? 0 : prev + 1
          )
        }
        break
      case 'ArrowUp':
        e.preventDefault()
        if (showPresets) {
          setHighlightedPresetIndex(prev =>
            prev <= 0 ? filteredPresets.length - 1 : prev - 1
          )
        }
        break
      case 'ArrowLeft':
        if (!searchText && highlightedDate) {
          e.preventDefault()
          const newDate = new Date(highlightedDate)
          newDate.setDate(newDate.getDate() - 1)
          setHighlightedDate(newDate)
          if (newDate.getMonth() !== viewDate.getMonth()) {
            setViewDate(new Date(newDate.getFullYear(), newDate.getMonth(), 1))
          }
        }
        break
      case 'ArrowRight':
        if (!searchText && highlightedDate) {
          e.preventDefault()
          const newDate = new Date(highlightedDate)
          newDate.setDate(newDate.getDate() + 1)
          setHighlightedDate(newDate)
          if (newDate.getMonth() !== viewDate.getMonth()) {
            setViewDate(new Date(newDate.getFullYear(), newDate.getMonth(), 1))
          }
        }
        break
    }
  }, [closePicker, filteredPresets, handlePreset, handleSelectDate, highlightedDate, highlightedPresetIndex, parsedSearchDate, searchText, showPresets, viewDate])

  const handlePrevMonth = useCallback(() => {
    setViewDate(new Date(viewDate.getFullYear(), viewDate.getMonth() - 1, 1))
  }, [viewDate])

  const handleNextMonth = useCallback(() => {
    setViewDate(new Date(viewDate.getFullYear(), viewDate.getMonth() + 1, 1))
  }, [viewDate])

  const handleSelectMonth = useCallback(
    (month: number) => {
      setViewDate(new Date(viewDate.getFullYear(), month, 1))
      setShowMonthSelector(false)
    },
    [viewDate]
  )

  const handleTriggerClick = useCallback(() => {
    if (isOpen) {
      closePicker()
    } else {
      openPicker()
    }
  }, [isOpen, closePicker, openPicker])

  const modeClass = mode === 'tag' ? 'ir-date-picker--tag' : 'ir-date-picker--input'

  return (
    <div
      ref={containerRef}
      className={clsx('ir-date-picker', modeClass, className)}
      {...props}
    >
      <button
        type="button"
        className={clsx(
          'ir-date-picker__trigger',
          isOpen && 'ir-date-picker__trigger--active',
          !value && 'ir-date-picker__trigger--empty'
        )}
        onClick={handleTriggerClick}
        disabled={disabled || readOnly}
      >
        {mode === 'tag' ? (
          value ? (
            <>
              {label && <span className="ir-date-picker__label">{label}:</span>}
              <span className="ir-date-picker__value">{formatDateSmart(value)}</span>
              {!readOnly && (
                <button
                  type="button"
                  className="ir-date-picker__clear"
                  onClick={handleClear}
                  aria-label="Clear date"
                >
                  <X width={12} height={12} />
                </button>
              )}
            </>
          ) : (
            <span className="ir-date-picker__add">+ Add {label?.toLowerCase() ?? 'date'}</span>
          )
        ) : (
          <>
            {label && value && <span className="ir-date-picker__label">{label}:</span>}
            <span className="ir-date-picker__value">{value ? formatDateSmart(value) : placeholder}</span>
            <span className="ir-date-picker__arrow">▼</span>
          </>
        )}
      </button>

      {isOpen && (
        <>
          <div className="ir-date-picker__backdrop" onClick={closePicker} />
          <div className="ir-date-picker__panel">
            {/* Input zone */}
            <div className="ir-date-picker__input-zone">
              <input
                ref={inputRef}
                type="text"
                className="ir-date-picker__search"
                placeholder="Search or type date..."
                value={searchText}
                onChange={handleSearchInput}
                onKeyDown={handleKeyDown}
              />
              {value && (
                <button
                  type="button"
                  className="ir-date-picker__clear-input"
                  onClick={() => handleSelectDate(null)}
                >
                  ×
                </button>
              )}
            </div>

            {/* Presets */}
            {showPresets && (
              <div className="ir-date-picker__presets">
                {filteredPresets.map((preset, index) => (
                  <button
                    key={preset.label}
                    type="button"
                    className={clsx(
                      'ir-date-picker__preset',
                      index === highlightedPresetIndex && 'ir-date-picker__preset--highlighted'
                    )}
                    onClick={() => handlePreset(preset)}
                  >
                    {preset.label}
                  </button>
                ))}
              </div>
            )}

            {/* Calendar or Month Selector */}
            {showMonthSelector ? (
              <div className="ir-date-picker__month-selector">
                <div className="ir-date-picker__year-nav">
                  <button
                    type="button"
                    className="ir-date-picker__nav-btn"
                    onClick={() => setViewDate(new Date(viewDate.getFullYear() - 1, viewDate.getMonth(), 1))}
                  >
                    <ChevronLeft width={16} height={16} />
                  </button>
                  <span className="ir-date-picker__year">{viewDate.getFullYear()}</span>
                  <button
                    type="button"
                    className="ir-date-picker__nav-btn"
                    onClick={() => setViewDate(new Date(viewDate.getFullYear() + 1, viewDate.getMonth(), 1))}
                  >
                    <ChevronRight width={16} height={16} />
                  </button>
                </div>
                <div className="ir-date-picker__months">
                  {MONTHS.map((month, i) => (
                    <button
                      key={month}
                      type="button"
                      className={clsx(
                        'ir-date-picker__month',
                        i === viewDate.getMonth() && 'ir-date-picker__month--current'
                      )}
                      onClick={() => handleSelectMonth(i)}
                    >
                      {month}
                    </button>
                  ))}
                </div>
              </div>
            ) : (
              <div className="ir-date-picker__calendar">
                <div className="ir-date-picker__calendar-header">
                  <button
                    type="button"
                    className="ir-date-picker__nav-btn"
                    onClick={handlePrevMonth}
                  >
                    <ChevronLeft width={16} height={16} />
                  </button>
                  <button
                    type="button"
                    className="ir-date-picker__month-year"
                    onClick={() => setShowMonthSelector(true)}
                  >
                    {MONTHS_FULL[viewDate.getMonth()]} {viewDate.getFullYear()}
                  </button>
                  <button
                    type="button"
                    className="ir-date-picker__nav-btn"
                    onClick={handleNextMonth}
                  >
                    <ChevronRight width={16} height={16} />
                  </button>
                </div>
                <div className="ir-date-picker__weekdays">
                  {WEEKDAYS.map((day) => (
                    <span key={day}>{day}</span>
                  ))}
                </div>
                <div className="ir-date-picker__days">
                  {days.map((day, i) => {
                    const isCurrentMonth = day.getMonth() === viewDate.getMonth()
                    const isToday = isSameDay(day, today)
                    const isSelected = value && isSameDay(day, value)
                    const isHighlighted = highlightedDate && isSameDay(day, highlightedDate)

                    return (
                      <button
                        key={i}
                        type="button"
                        className={clsx(
                          'ir-date-picker__day',
                          !isCurrentMonth && 'ir-date-picker__day--other-month',
                          isToday && 'ir-date-picker__day--today',
                          isSelected && 'ir-date-picker__day--selected',
                          isHighlighted && !isSelected && 'ir-date-picker__day--highlighted'
                        )}
                        onClick={() => handleSelectDate(day)}
                      >
                        {day.getDate()}
                      </button>
                    )
                  })}
                </div>
              </div>
            )}
          </div>
        </>
      )}
    </div>
  )
})
