import { type TextareaHTMLAttributes, forwardRef, useCallback } from 'react'
import { clsx } from 'clsx'

interface IrTextareaProps extends Omit<TextareaHTMLAttributes<HTMLTextAreaElement>, 'onChange'> {
  value?: string
  onChange?: (value: string) => void
}

export const IrTextarea = forwardRef<HTMLTextAreaElement, IrTextareaProps>(
  ({ className, value, onChange, ...props }, ref) => {
    const handleChange = useCallback(
      (e: React.ChangeEvent<HTMLTextAreaElement>) => {
        onChange?.(e.target.value)
      },
      [onChange]
    )

    return (
      <textarea
        ref={ref}
        className={clsx('ir-textarea', className)}
        value={value}
        onChange={handleChange}
        {...props}
      />
    )
  }
)

IrTextarea.displayName = 'IrTextarea'
