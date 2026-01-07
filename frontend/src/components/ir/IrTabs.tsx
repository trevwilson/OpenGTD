import { type HTMLAttributes, type ReactNode } from 'react'
import { clsx } from 'clsx'

export interface IrTabsProps extends HTMLAttributes<HTMLDivElement> {
  children?: ReactNode
}

export function IrTabs({ className, children, ...props }: IrTabsProps) {
  return (
    <div className={clsx('ir-tabs', className)} role="tablist" {...props}>
      {children}
    </div>
  )
}

export interface IrTabProps extends HTMLAttributes<HTMLButtonElement> {
  label: string
  active?: boolean
  count?: number
  onClick?: () => void
}

export function IrTab({ label, active, count, onClick, className, ...props }: IrTabProps) {
  return (
    <button
      type="button"
      role="tab"
      aria-selected={active}
      className={clsx('ir-tab', active && 'active', className)}
      onClick={onClick}
      {...props}
    >
      {label}
      {count !== undefined && <span className="ir-tab-count">{count}</span>}
    </button>
  )
}
