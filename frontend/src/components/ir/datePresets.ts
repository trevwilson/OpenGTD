export interface DatePreset {
  label: string
  getDate: () => Date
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
