import { type HTMLAttributes } from 'react'
import { clsx } from 'clsx'

interface IrFieldErrorProps extends HTMLAttributes<HTMLSpanElement> {
  message?: string
}

export function IrFieldError({ message, className, ...props }: IrFieldErrorProps) {
  if (!message) return null

  return (
    <span className={clsx('ir-field-error', className)} {...props}>
      {message}
    </span>
  )
}
