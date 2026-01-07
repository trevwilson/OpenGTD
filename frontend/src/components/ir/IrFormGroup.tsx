import { type HTMLAttributes, type ReactNode } from 'react'
import { clsx } from 'clsx'

interface IrFormGroupProps extends HTMLAttributes<HTMLDivElement> {
  label?: string
  required?: boolean
  hint?: string
  error?: string
  children?: ReactNode
}

export function IrFormGroup({
  label,
  required,
  hint,
  error,
  className,
  children,
  ...props
}: IrFormGroupProps) {
  return (
    <div className={clsx('ir-form-group', className)} {...props}>
      {label && (
        <label className={clsx('ir-label', required && 'ir-label-required')}>
          {label}
        </label>
      )}
      {children}
      {hint && !error && <span className="ir-hint">{hint}</span>}
      {error && <span className="ir-field-error">{error}</span>}
    </div>
  )
}
