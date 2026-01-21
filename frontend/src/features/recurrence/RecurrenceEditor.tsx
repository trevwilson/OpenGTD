import { useState, useCallback, useEffect } from 'react'
import { IrSelect } from '@/components/ir/IrSelect'
import { IrInput } from '@/components/ir/IrInput'
import { IrFormGroup } from '@/components/ir/IrFormGroup'
import { clsx } from 'clsx'
import {
  RecurrenceType,
  RecurrenceFrequency,
  DaysOfWeek,
  IntervalUnit,
  type CreateRecurrencePattern,
} from '@/types'
import { parseRecurrence, formatRecurrence, type ParsedRecurrence } from './RecurrenceParser'

interface RecurrenceEditorProps {
  value?: Partial<CreateRecurrencePattern>
  onChange?: (value: Partial<CreateRecurrencePattern>) => void
  className?: string
}

const DAYS_OF_WEEK = [
  { value: DaysOfWeek.Monday, label: 'Mon' },
  { value: DaysOfWeek.Tuesday, label: 'Tue' },
  { value: DaysOfWeek.Wednesday, label: 'Wed' },
  { value: DaysOfWeek.Thursday, label: 'Thu' },
  { value: DaysOfWeek.Friday, label: 'Fri' },
  { value: DaysOfWeek.Saturday, label: 'Sat' },
  { value: DaysOfWeek.Sunday, label: 'Sun' },
]

export function RecurrenceEditor({ value, onChange, className }: RecurrenceEditorProps) {
  const [nlInput, setNlInput] = useState('')
  const [showAdvanced, setShowAdvanced] = useState(false)

  // Local state for form values
  const [type, setType] = useState<RecurrenceType>(value?.type ?? RecurrenceType.Fixed)
  const [frequency, setFrequency] = useState<RecurrenceFrequency | undefined>(value?.frequency)
  const [fixedInterval, setFixedInterval] = useState(value?.fixedInterval ?? 1)
  const [daysOfWeek, setDaysOfWeek] = useState<number>(value?.daysOfWeek ?? 0)
  const [dayOfMonth, setDayOfMonth] = useState<number | undefined>(value?.dayOfMonth)
  const [weekOfMonth, setWeekOfMonth] = useState<number | undefined>(value?.weekOfMonth)
  const [intervalValue, setIntervalValue] = useState<number | undefined>(value?.intervalValue)
  const [intervalUnit, setIntervalUnit] = useState<IntervalUnit | undefined>(value?.intervalUnit)

  // Sync state when value prop changes (e.g., parent changes edited item)
  useEffect(() => {
    if (value?.type !== undefined) setType(value.type)
    if (value?.frequency !== undefined) setFrequency(value.frequency)
    if (value?.fixedInterval !== undefined) setFixedInterval(value.fixedInterval)
    if (value?.daysOfWeek !== undefined) setDaysOfWeek(value.daysOfWeek)
    if (value?.dayOfMonth !== undefined) setDayOfMonth(value.dayOfMonth)
    if (value?.weekOfMonth !== undefined) setWeekOfMonth(value.weekOfMonth)
    if (value?.intervalValue !== undefined) setIntervalValue(value.intervalValue)
    if (value?.intervalUnit !== undefined) setIntervalUnit(value.intervalUnit)
  }, [value?.type, value?.frequency, value?.fixedInterval, value?.daysOfWeek, value?.dayOfMonth, value?.weekOfMonth, value?.intervalValue, value?.intervalUnit])

  // Emit changes
  const emitChange = useCallback(() => {
    onChange?.({
      type,
      frequency: type === RecurrenceType.Fixed ? frequency : undefined,
      fixedInterval: type === RecurrenceType.Fixed ? fixedInterval : undefined,
      daysOfWeek: type === RecurrenceType.Fixed
        && (frequency === RecurrenceFrequency.Weekly || (frequency === RecurrenceFrequency.Monthly && weekOfMonth))
        ? daysOfWeek
        : undefined,
      dayOfMonth: type === RecurrenceType.Fixed && frequency === RecurrenceFrequency.Monthly && !weekOfMonth ? dayOfMonth : undefined,
      weekOfMonth: type === RecurrenceType.Fixed && frequency === RecurrenceFrequency.Monthly ? weekOfMonth : undefined,
      intervalValue: type === RecurrenceType.Relative ? intervalValue : undefined,
      intervalUnit: type === RecurrenceType.Relative ? intervalUnit : undefined,
    })
  }, [type, frequency, fixedInterval, daysOfWeek, dayOfMonth, weekOfMonth, intervalValue, intervalUnit, onChange])

  useEffect(() => {
    emitChange()
  }, [emitChange])

  // Handle natural language input
  const handleNlBlur = useCallback(() => {
    const parsed = parseRecurrence(nlInput)
    if (parsed) {
      setType(parsed.type)
      if (parsed.frequency !== undefined) setFrequency(parsed.frequency)
      if (parsed.fixedInterval !== undefined) setFixedInterval(parsed.fixedInterval)
      if (parsed.daysOfWeek !== undefined) setDaysOfWeek(parsed.daysOfWeek)
      if (parsed.dayOfMonth !== undefined) setDayOfMonth(parsed.dayOfMonth)
      if (parsed.weekOfMonth !== undefined) setWeekOfMonth(parsed.weekOfMonth)
      if (parsed.intervalValue !== undefined) setIntervalValue(parsed.intervalValue)
      if (parsed.intervalUnit !== undefined) setIntervalUnit(parsed.intervalUnit)
    }
  }, [nlInput])

  // Toggle day of week
  const toggleDay = useCallback((day: DaysOfWeek) => {
    setDaysOfWeek(prev => prev ^ day)
  }, [])

  // Generate preview text
  const getPreview = useCallback((): string => {
    const pattern: ParsedRecurrence = {
      type,
      frequency,
      fixedInterval,
      daysOfWeek: daysOfWeek as DaysOfWeek,
      dayOfMonth,
      weekOfMonth,
      intervalValue,
      intervalUnit,
    }
    return formatRecurrence(pattern)
  }, [type, frequency, fixedInterval, daysOfWeek, dayOfMonth, weekOfMonth, intervalValue, intervalUnit])

  return (
    <div className={clsx('ir-recurrence-editor', className)}>
      {/* Natural language input */}
      <IrFormGroup label="Quick entry" hint='e.g., "every Monday", "3 days after completion"'>
        <IrInput
          value={nlInput}
          onChange={(v) => setNlInput(v)}
          onBlur={handleNlBlur}
          placeholder='Type pattern like "every 2 weeks"'
        />
      </IrFormGroup>

      <button
        type="button"
        className="ir-text-button mt-2 mb-3"
        onClick={() => setShowAdvanced(!showAdvanced)}
      >
        {showAdvanced ? 'Hide' : 'Show'} advanced options
      </button>

      {showAdvanced && (
        <>
          {/* Recurrence type */}
          <IrFormGroup label="Recurrence type">
            <IrSelect
              value={type.toString()}
              onChange={(v) => setType(parseInt(v) as RecurrenceType)}
            >
              <option value={RecurrenceType.Fixed.toString()}>Fixed schedule (calendar-based)</option>
              <option value={RecurrenceType.Relative.toString()}>After completion</option>
            </IrSelect>
          </IrFormGroup>

          {type === RecurrenceType.Fixed && (
            <>
              {/* Frequency */}
              <IrFormGroup label="Frequency">
                <IrSelect
                  value={frequency?.toString() ?? ''}
                  onChange={(v) => setFrequency(v ? parseInt(v) as RecurrenceFrequency : undefined)}
                >
                  <option value="">Select frequency...</option>
                  <option value={RecurrenceFrequency.Daily.toString()}>Daily</option>
                  <option value={RecurrenceFrequency.Weekly.toString()}>Weekly</option>
                  <option value={RecurrenceFrequency.Monthly.toString()}>Monthly</option>
                  <option value={RecurrenceFrequency.Yearly.toString()}>Yearly</option>
                </IrSelect>
              </IrFormGroup>

              {/* Interval */}
              <IrFormGroup label="Repeat every">
                <div className="flex items-center gap-2">
                  <IrInput
                    type="number"
                    min={1}
                    max={365}
                    value={fixedInterval.toString()}
                    onChange={(v) => setFixedInterval(parseInt(v) || 1)}
                    className="w-20"
                  />
                  <span>
                    {frequency === RecurrenceFrequency.Daily && 'day(s)'}
                    {frequency === RecurrenceFrequency.Weekly && 'week(s)'}
                    {frequency === RecurrenceFrequency.Monthly && 'month(s)'}
                    {frequency === RecurrenceFrequency.Yearly && 'year(s)'}
                    {frequency === undefined && 'period(s)'}
                  </span>
                </div>
              </IrFormGroup>

              {/* Days of week (for weekly) */}
              {frequency === RecurrenceFrequency.Weekly && (
                <IrFormGroup label="On days">
                  <div className="flex flex-wrap gap-2">
                    {DAYS_OF_WEEK.map((day) => (
                      <button
                        key={day.value}
                        type="button"
                        className={clsx(
                          'ir-day-toggle',
                          (daysOfWeek & day.value) !== 0 && 'ir-day-toggle-active'
                        )}
                        onClick={() => toggleDay(day.value)}
                      >
                        {day.label}
                      </button>
                    ))}
                  </div>
                </IrFormGroup>
              )}

              {/* Day of month / Week of month (for monthly) */}
              {frequency === RecurrenceFrequency.Monthly && (
                <IrFormGroup label="On">
                  <div className="flex items-center gap-2">
                    <IrSelect
                      value={weekOfMonth?.toString() ?? ''}
                      onChange={(v) => {
                        setWeekOfMonth(v ? parseInt(v) : undefined)
                        if (v) setDayOfMonth(undefined)
                      }}
                      className="w-24"
                    >
                      <option value="">Day...</option>
                      <option value="1">1st</option>
                      <option value="2">2nd</option>
                      <option value="3">3rd</option>
                      <option value="4">4th</option>
                      <option value="5">Last</option>
                    </IrSelect>

                    {weekOfMonth ? (
                      <IrSelect
                        value={daysOfWeek.toString()}
                        onChange={(v) => setDaysOfWeek(parseInt(v))}
                      >
                        <option value={DaysOfWeek.Monday.toString()}>Monday</option>
                        <option value={DaysOfWeek.Tuesday.toString()}>Tuesday</option>
                        <option value={DaysOfWeek.Wednesday.toString()}>Wednesday</option>
                        <option value={DaysOfWeek.Thursday.toString()}>Thursday</option>
                        <option value={DaysOfWeek.Friday.toString()}>Friday</option>
                        <option value={DaysOfWeek.Saturday.toString()}>Saturday</option>
                        <option value={DaysOfWeek.Sunday.toString()}>Sunday</option>
                      </IrSelect>
                    ) : (
                      <IrInput
                        type="number"
                        min={1}
                        max={31}
                        value={dayOfMonth?.toString() ?? ''}
                        onChange={(v) => setDayOfMonth(v ? parseInt(v) : undefined)}
                        placeholder="Day of month"
                        className="w-32"
                      />
                    )}
                  </div>
                </IrFormGroup>
              )}
            </>
          )}

          {type === RecurrenceType.Relative && (
            <IrFormGroup label="Repeat after">
              <div className="flex items-center gap-2">
                <IrInput
                  type="number"
                  min={1}
                  max={365}
                  value={intervalValue?.toString() ?? ''}
                  onChange={(v) => setIntervalValue(v ? parseInt(v) : undefined)}
                  className="w-20"
                />
                <IrSelect
                  value={intervalUnit?.toString() ?? ''}
                  onChange={(v) => setIntervalUnit(v ? parseInt(v) as IntervalUnit : undefined)}
                >
                  <option value="">Select...</option>
                  <option value={IntervalUnit.Days.toString()}>days</option>
                  <option value={IntervalUnit.Weeks.toString()}>weeks</option>
                  <option value={IntervalUnit.Months.toString()}>months</option>
                </IrSelect>
                <span>after completion</span>
              </div>
            </IrFormGroup>
          )}
        </>
      )}

      {/* Preview */}
      <div className="ir-recurrence-preview mt-3">
        <span className="ir-label">Preview:</span>
        <span className="ir-badge ir-badge-info ml-2">{getPreview()}</span>
      </div>
    </div>
  )
}
