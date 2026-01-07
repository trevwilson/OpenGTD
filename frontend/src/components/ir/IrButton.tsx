import { type ButtonHTMLAttributes, type ReactNode, forwardRef } from 'react'
import { clsx } from 'clsx'

export type IrButtonVariant =
  | 'primary'
  | 'secondary'
  | 'danger'
  | 'warning'
  | 'ghost'
  | 'success'
  | 'info'

export type IrButtonSize = 'normal' | 'small'

interface IrButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: IrButtonVariant
  size?: IrButtonSize
  isIcon?: boolean
  children?: ReactNode
}

export const IrButton = forwardRef<HTMLButtonElement, IrButtonProps>(
  ({ variant = 'primary', size = 'normal', isIcon, className, children, ...props }, ref) => {
    const variantClass = {
      primary: 'ir-btn-primary',
      secondary: 'ir-btn-secondary',
      danger: 'ir-btn-danger',
      warning: 'ir-btn-warning',
      ghost: 'ir-btn-ghost',
      success: 'ir-btn-success',
      info: 'ir-btn-info',
    }[variant]

    const sizeClass = size === 'small' ? 'ir-btn-sm' : ''

    return (
      <button
        ref={ref}
        className={clsx('ir-btn', variantClass, sizeClass, isIcon && 'ir-btn-icon', className)}
        {...props}
      >
        {children}
      </button>
    )
  }
)

IrButton.displayName = 'IrButton'
