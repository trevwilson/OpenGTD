import { type ReactNode, useEffect, useCallback } from 'react'
import { clsx } from 'clsx'
import { X } from 'lucide-react'

export type IrModalSize = 'small' | 'default' | 'medium' | 'large'

interface IrModalProps {
  show: boolean
  title: string
  size?: IrModalSize
  onClose: () => void
  children?: ReactNode
  footer?: ReactNode
}

export function IrModal({
  show,
  title,
  size = 'default',
  onClose,
  children,
  footer,
}: IrModalProps) {
  const handleBackdropClick = useCallback(
    (e: React.MouseEvent) => {
      if (e.target === e.currentTarget) {
        onClose()
      }
    },
    [onClose]
  )

  const handleKeyDown = useCallback(
    (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        onClose()
      }
    },
    [onClose]
  )

  useEffect(() => {
    if (!show) return

    document.addEventListener('keydown', handleKeyDown)
    document.body.style.overflow = 'hidden'

    return () => {
      document.removeEventListener('keydown', handleKeyDown)
      document.body.style.overflow = ''
    }
  }, [show, handleKeyDown])

  if (!show) return null

  const sizeClasses: Record<IrModalSize, string> = {
    small: 'ir-modal-sm',
    default: '',
    medium: 'ir-modal-md',
    large: 'ir-modal-lg',
  }
  const sizeClass = sizeClasses[size]

  return (
    <div
      className="ir-modal-backdrop"
      onMouseDown={handleBackdropClick}
      role="presentation"
    >
      <div
        className={clsx('ir-modal', sizeClass)}
        role="dialog"
        aria-modal="true"
        aria-labelledby="modal-title"
        onClick={(e) => e.stopPropagation()}
        onKeyDown={(e) => e.stopPropagation()}
      >
        <div className="ir-modal-header">
          <h2 id="modal-title" className="ir-modal-title">
            {title}
          </h2>
          <button
            type="button"
            className="ir-modal-close"
            onClick={onClose}
            aria-label="Close"
          >
            <X width={18} height={18} />
          </button>
        </div>
        <div className="ir-modal-body">{children}</div>
        {footer && <div className="ir-modal-footer">{footer}</div>}
      </div>
    </div>
  )
}
