import { type HTMLAttributes, type ReactNode } from 'react'
import { clsx } from 'clsx'
import { Info, CheckCircle, AlertTriangle, XCircle } from 'lucide-react'

export type IrAlertVariant = 'info' | 'success' | 'warning' | 'danger'

interface IrAlertProps extends HTMLAttributes<HTMLDivElement> {
  variant?: IrAlertVariant
  title?: string
  children?: ReactNode
}

export function IrAlert({
  variant = 'info',
  title,
  className,
  children,
  ...props
}: IrAlertProps) {
  const variantClass = {
    info: 'ir-alert-info',
    success: 'ir-alert-success',
    warning: 'ir-alert-warning',
    danger: 'ir-alert-danger',
  }[variant]

  const Icon = {
    info: Info,
    success: CheckCircle,
    warning: AlertTriangle,
    danger: XCircle,
  }[variant]

  return (
    <div className={clsx('ir-alert', variantClass, className)} {...props}>
      <Icon className="ir-alert-icon" />
      <div className="ir-alert-content">
        {title && <h4 className="ir-alert-title">{title}</h4>}
        {children && <p className="ir-alert-message">{children}</p>}
      </div>
    </div>
  )
}
