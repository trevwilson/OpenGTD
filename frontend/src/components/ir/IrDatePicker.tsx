import { useState, useCallback, useRef, useEffect, type HTMLAttributes } from 'react'
import { clsx } from 'clsx'
import { ChevronLeft, ChevronRight, Calendar, X } from 'lucide-react'

export type IrDatePickerMode = 'input' | 'tag'

interface IrDatePickerProps extends Omit<HTMLAttributes<HTMLDivElement>, 'onChange'> {
  value?: Date | null
  mode?: IrDatePickerMode
  label?: string
  placeholder?: string
  disabled?: boolean
  onChange?: (date: Date | null) => void
}

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
const WEEKDAYS = ['Su', 'Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa']

const PRESETS = [
  { label: 'Today', offset: 0 },
  { label: 'Tomorrow', offset: 1 },
  { label: 'Next Week', offset: 7 },
  { label: 'Next Month', offset: 30 },
]

function formatDate(date: Date): string {
  return date.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })
}

function getDaysInMonth(year: number, month: number): Date[] {
  const days: Date[] = []
  const firstDay = new Date(year, month, 1)
  const lastDay = new Date(year, month + 1, 0)

  // Add days from previous month to fill the first week
  const startDayOfWeek = firstDay.getDay()
  for (let i = startDayOfWeek - 1; i >= 0; i--) {
    days.push(new Date(year, month, -i))
  }

  // Add days of current month
  for (let d = 1; d <= lastDay.getDate(); d++) {
    days.push(new Date(year, month, d))
  }

  // Add days from next month to fill the last week
  const remainingDays = 42 - days.length // 6 rows * 7 days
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

export function IrDatePicker({
  value,
  mode = 'input',
  label,
  placeholder = 'Select date...',
  disabled,
  className,
  onChange,
  ...props
}: IrDatePickerProps) {
  const [isOpen, setIsOpen] = useState(false)
  const [viewDate, setViewDate] = useState(value || new Date())
  const [showMonthSelector, setShowMonthSelector] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)

  const today = new Date()
  const days = getDaysInMonth(viewDate.getFullYear(), viewDate.getMonth())

  useEffect(() => {
    if (value) {
      setViewDate(value)
    }
  }, [value])

  useEffect(() => {
    if (!isOpen) return

    const handleClickOutside = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        setIsOpen(false)
        setShowMonthSelector(false)
      }
    }

    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [isOpen])

  const handleSelectDate = useCallback(
    (date: Date) => {
      onChange?.(date)
      setIsOpen(false)
      setShowMonthSelector(false)
    },
    [onChange]
  )

  const handlePreset = useCallback(
    (offset: number) => {
      const date = new Date()
      date.setDate(date.getDate() + offset)
      handleSelectDate(date)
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
        onClick={() => !disabled && setIsOpen(!isOpen)}
        disabled={disabled}
      >
        {mode === 'input' && <Calendar className="ir-date-picker__icon" />}
        {label && <span className="ir-date-picker__label">{label}</span>}
        {value ? (
          <>
            <span className="ir-date-picker__value">{formatDate(value)}</span>
            {mode === 'tag' && (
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
          <span className="ir-date-picker__add">{placeholder}</span>
        )}
        {mode === 'input' && <span className="ir-date-picker__arrow">▼</span>}
      </button>

      {isOpen && (
        <div className="ir-date-picker__panel">
          {/* Presets */}
          <div className="ir-date-picker__presets">
            {PRESETS.map(({ label, offset }) => (
              <button
                key={label}
                type="button"
                className="ir-date-picker__preset"
                onClick={() => handlePreset(offset)}
              >
                {label}
              </button>
            ))}
          </div>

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
                  {MONTHS[viewDate.getMonth()]} {viewDate.getFullYear()}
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

                  return (
                    <button
                      key={i}
                      type="button"
                      className={clsx(
                        'ir-date-picker__day',
                        !isCurrentMonth && 'ir-date-picker__day--other-month',
                        isToday && 'ir-date-picker__day--today',
                        isSelected && 'ir-date-picker__day--selected'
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
      )}
    </div>
  )
}
