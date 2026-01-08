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
    <div className={clsx('ir-page-header', className)} {...props}>
      <div>
        {backLink && (
          <Link to={backLink} className="ir-back-link">
            <ArrowLeft width={16} height={16} />
            {backLabel && <span>{backLabel}</span>}
          </Link>
        )}
        <h1 className="ir-page-title">{title}</h1>
        {subtitle && <p className="ir-page-subtitle">{subtitle}</p>}
        {count !== undefined && <p className="ir-page-subtitle">{count} items</p>}
      </div>
      {children && <div className="ir-page-actions">{children}</div>}
    </div>
  )
}
