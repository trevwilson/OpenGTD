import { type InputHTMLAttributes, forwardRef, useCallback, type KeyboardEvent } from 'react'
import { clsx } from 'clsx'

interface IrInputProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'onChange'> {
  value?: string
  onChange?: (value: string) => void
  onEnter?: () => void
}

export const IrInput = forwardRef<HTMLInputElement, IrInputProps>(
  ({ className, value, onChange, onEnter, ...props }, ref) => {
    const handleChange = useCallback(
      (e: React.ChangeEvent<HTMLInputElement>) => {
        onChange?.(e.target.value)
      },
      [onChange]
    )

    const handleKeyDown = useCallback(
      (e: KeyboardEvent<HTMLInputElement>) => {
        if (e.key === 'Enter' && onEnter) {
          e.preventDefault()
          onEnter()
        }
      },
      [onEnter]
    )

    return (
      <input
        ref={ref}
        type="text"
        className={clsx('ir-input', className)}
        value={value}
        onChange={handleChange}
        onKeyDown={onEnter ? handleKeyDown : undefined}
        {...props}
      />
    )
  }
)

IrInput.displayName = 'IrInput'
