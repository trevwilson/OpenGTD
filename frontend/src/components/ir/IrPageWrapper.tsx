import { type HTMLAttributes, type ReactNode } from 'react'
import { clsx } from 'clsx'

interface IrPageWrapperProps extends HTMLAttributes<HTMLDivElement> {
  children?: ReactNode
}

export function IrPageWrapper({ className, children, ...props }: IrPageWrapperProps) {
  return (
    <div className={clsx('theme-ink-refined p-6', className)} {...props}>
      {children}
    </div>
  )
}
