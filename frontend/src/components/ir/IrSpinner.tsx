import { type HTMLAttributes } from 'react'
import { clsx } from 'clsx'

export type IrSpinnerSize = 'small' | 'normal' | 'large'

interface IrSpinnerProps extends HTMLAttributes<HTMLDivElement> {
  size?: IrSpinnerSize
}

export function IrSpinner({ size = 'normal', className, ...props }: IrSpinnerProps) {
  const sizeClass = {
    small: 'ir-spinner-sm',
    normal: '',
    large: 'ir-spinner-lg',
  }[size]

  return <div className={clsx('ir-spinner', sizeClass, className)} {...props} />
}

interface IrLoadingProps extends HTMLAttributes<HTMLDivElement> {
  text?: string
  size?: IrSpinnerSize
}

export function IrLoading({ text, size = 'normal', className, ...props }: IrLoadingProps) {
  return (
    <div className={clsx('ir-loading', className)} {...props}>
      <IrSpinner size={size} />
      {text && <span className="ir-loading-text">{text}</span>}
    </div>
  )
}
