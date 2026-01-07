import { type HTMLAttributes, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { clsx } from 'clsx'
import { ArrowLeft } from 'lucide-react'

export interface IrHeaderProps extends HTMLAttributes<HTMLElement> {
  title: string
  subtitle?: string
  count?: number
  backLink?: string
  backLabel?: string
  children?: ReactNode
}

export function IrHeader({
  title,
  subtitle,
  count,
  backLink,
  backLabel,
  children,
  className,
  ...props
}: IrHeaderProps) {
  return (
    <header className={clsx('ir-header', className)} {...props}>
      <div className="ir-header-left">
        {backLink && (
          <Link to={backLink} className="ir-back-link">
            <ArrowLeft className="w-4 h-4" />
            {backLabel && <span>{backLabel}</span>}
          </Link>
        )}
        <div>
          <h1>{title}</h1>
          {subtitle && <span className="ir-header-subtitle">{subtitle}</span>}
          {count !== undefined && <span className="ir-count">{count} items</span>}
        </div>
      </div>
      {children && <div className="ir-header-actions">{children}</div>}
    </header>
  )
}
