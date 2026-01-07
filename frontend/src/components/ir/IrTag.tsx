import { type HTMLAttributes, type ReactNode } from 'react'
import { clsx } from 'clsx'

export type IrTagType = 'default' | 'context' | 'project' | 'energy' | 'deadline'

interface IrTagProps extends HTMLAttributes<HTMLSpanElement> {
  type?: IrTagType
  icon?: ReactNode
  children?: ReactNode
}

export function IrTag({
  type = 'default',
  icon,
  className,
  children,
  ...props
}: IrTagProps) {
  const typeClass = {
    default: '',
    context: 'ir-tag-context',
    project: 'ir-tag-project',
    energy: 'ir-tag-energy',
    deadline: 'ir-tag-deadline',
  }[type]

  return (
    <span className={clsx('ir-tag', typeClass, className)} {...props}>
      {icon}
      {children}
    </span>
  )
}
