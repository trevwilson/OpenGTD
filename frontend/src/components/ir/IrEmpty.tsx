import { type HTMLAttributes, type ReactNode } from 'react'
import { clsx } from 'clsx'

interface IrEmptyProps extends HTMLAttributes<HTMLDivElement> {
  icon?: ReactNode
  title: string
  description?: string
  action?: ReactNode
}

export function IrEmpty({
  icon,
  title,
  description,
  action,
  className,
  ...props
}: IrEmptyProps) {
  return (
    <div className={clsx('ir-empty', className)} {...props}>
      {icon && <div className="ir-empty-icon">{icon}</div>}
      <h3 className="ir-empty-title">{title}</h3>
      {description && <p className="ir-empty-desc">{description}</p>}
      {action}
    </div>
  )
}
