import { type SelectHTMLAttributes, forwardRef, useCallback, type ReactNode } from 'react'
import { clsx } from 'clsx'

interface IrSelectProps extends Omit<SelectHTMLAttributes<HTMLSelectElement>, 'onChange'> {
  value?: string | number
  onChange?: (value: string) => void
  children?: ReactNode
}

export const IrSelect = forwardRef<HTMLSelectElement, IrSelectProps>(
  ({ className, value, onChange, children, ...props }, ref) => {
    const handleChange = useCallback(
      (e: React.ChangeEvent<HTMLSelectElement>) => {
        onChange?.(e.target.value)
      },
      [onChange]
    )

    return (
      <select
        ref={ref}
        className={clsx('ir-select', className)}
        value={value}
        onChange={handleChange}
        {...props}
      >
        {children}
      </select>
    )
  }
)

IrSelect.displayName = 'IrSelect'
