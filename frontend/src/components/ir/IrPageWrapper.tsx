import { type HTMLAttributes, type ReactNode } from 'react'
import { clsx } from 'clsx'

interface IrPageWrapperProps extends HTMLAttributes<HTMLDivElement> {
  children?: ReactNode
}

export function IrPageWrapper({ className, children, ...props }: IrPageWrapperProps) {
  return (
    <div className={clsx('theme-ink-refined ir-page', className)} {...props}>
      {children}
    </div>
  )
}
