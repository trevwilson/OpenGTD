import { type HTMLAttributes, type ReactNode } from 'react'
import { clsx } from 'clsx'

interface IrFiltersProps extends HTMLAttributes<HTMLDivElement> {
  children?: ReactNode
}

export function IrFilters({ className, children, ...props }: IrFiltersProps) {
  return (
    <div className={clsx('ir-filters', className)} {...props}>
      {children}
    </div>
  )
}

interface IrFilterGroupProps extends HTMLAttributes<HTMLDivElement> {
  label: string
  children?: ReactNode
}

export function IrFilterGroup({
  label,
  className,
  children,
  ...props
}: IrFilterGroupProps) {
  return (
    <div className={clsx('ir-filter-group', className)} {...props}>
      <span className="ir-filter-label">{label}</span>
      {children}
    </div>
  )
}
