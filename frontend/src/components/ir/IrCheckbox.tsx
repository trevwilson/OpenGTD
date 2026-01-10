import { type InputHTMLAttributes, type ReactNode, forwardRef, useCallback } from 'react'
import { clsx } from 'clsx'

interface IrCheckboxProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'onChange' | 'type'> {
  checked?: boolean
  onChange?: (checked: boolean) => void
  label?: ReactNode
}

export const IrCheckbox = forwardRef<HTMLInputElement, IrCheckboxProps>(
  ({ className, checked, onChange, label, ...props }, ref) => {
    const handleChange = useCallback(
      (e: React.ChangeEvent<HTMLInputElement>) => {
        onChange?.(e.target.checked)
      },
      [onChange]
    )

    return (
      <label className={clsx('ir-checkbox', className)}>
        <input
          ref={ref}
          type="checkbox"
          checked={checked}
          onChange={handleChange}
          {...props}
        />
        {label && <span>{label}</span>}
      </label>
    )
  }
)

IrCheckbox.displayName = 'IrCheckbox'
