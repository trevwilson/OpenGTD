import { type HTMLAttributes, type ReactNode } from 'react'
import { clsx } from 'clsx'

interface IrCardGridProps extends HTMLAttributes<HTMLDivElement> {
  children?: ReactNode
}

export function IrCardGrid({ className, children, ...props }: IrCardGridProps) {
  return (
    <div className={clsx('ir-grid', className)} {...props}>
      {children}
    </div>
  )
}
