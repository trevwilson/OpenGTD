import { type SelectHTMLAttributes, forwardRef, useCallback, type ReactNode } from 'react'
import { clsx } from 'clsx'

export type IrInlineSelectVariant =
  | 'default'
  | 'status'
  | 'active'
  | 'onhold'
  | 'completed'
  | 'cancelled'
  | 'priority'
  | 'urgent'
  | 'high'
  | 'normal'
  | 'low'

interface IrInlineSelectProps extends Omit<SelectHTMLAttributes<HTMLSelectElement>, 'onChange'> {
  value?: string | number
  variant?: IrInlineSelectVariant
  onChange?: (value: string) => void
  children?: ReactNode
}

export const IrInlineSelect = forwardRef<HTMLSelectElement, IrInlineSelectProps>(
  ({ className, value, variant = 'default', onChange, children, ...props }, ref) => {
    const handleChange = useCallback(
      (e: React.ChangeEvent<HTMLSelectElement>) => {
        onChange?.(e.target.value)
      },
      [onChange]
    )

    const variantClass = {
      default: '',
      status: 'ir-inline-select-status',
      active: 'ir-inline-select-active',
      onhold: 'ir-inline-select-onhold',
      completed: 'ir-inline-select-completed',
      cancelled: 'ir-inline-select-cancelled',
      priority: 'ir-inline-select-priority',
      urgent: 'ir-inline-select-urgent',
      high: 'ir-inline-select-high',
      normal: 'ir-inline-select-normal',
      low: 'ir-inline-select-low',
    }[variant]

    return (
      <select
        ref={ref}
        className={clsx('ir-inline-select', variantClass, className)}
        value={value}
        onChange={handleChange}
        {...props}
      >
        {children}
      </select>
    )
  }
)

IrInlineSelect.displayName = 'IrInlineSelect'
