import { type HTMLAttributes, type ReactNode } from 'react'
import { clsx } from 'clsx'

export type IrBadgeVariant = 'success' | 'warning' | 'danger' | 'info' | 'neutral'

interface IrBadgeProps extends HTMLAttributes<HTMLSpanElement> {
  variant?: IrBadgeVariant
  children?: ReactNode
}

export function IrBadge({
  variant = 'success',
  className,
  children,
  ...props
}: IrBadgeProps) {
  const variantClass = {
    success: 'ir-badge-success',
    warning: 'ir-badge-warning',
    danger: 'ir-badge-danger',
    info: 'ir-badge-info',
    neutral: 'ir-badge-neutral',
  }[variant]

  return (
    <span className={clsx('ir-badge', variantClass, className)} {...props}>
      {children}
    </span>
  )
}
