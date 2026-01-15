import { type HTMLAttributes, type ReactNode, type KeyboardEvent, useCallback } from 'react'
import { clsx } from 'clsx'
import { Check } from 'lucide-react'
import { Priority } from '@/types'

interface IrCardProps extends HTMLAttributes<HTMLDivElement> {
  title: string
  description?: string
  priority?: Priority
  badgeText?: string
  headerBadges?: ReactNode
  tags?: ReactNode
  actions?: ReactNode
  onClick?: () => void
  onComplete?: () => void
}

export function IrCard({
  title,
  description,
  priority = Priority.None,
  badgeText,
  headerBadges,
  tags,
  actions,
  onClick,
  onComplete,
  className,
  ...props
}: IrCardProps) {
  const priorityClass = {
    [Priority.None]: '',
    [Priority.Low]: 'priority-low',
    [Priority.Normal]: 'priority-normal',
    [Priority.High]: 'priority-high',
    [Priority.Urgent]: 'priority-urgent',
  }[priority]

  const handleKeyDown = useCallback(
    (e: KeyboardEvent<HTMLDivElement>) => {
      if (onClick && (e.key === 'Enter' || e.key === ' ')) {
        e.preventDefault()
        onClick()
      }
    },
    [onClick]
  )

  const handleCompleteClick = useCallback(
    (e: React.MouseEvent) => {
      e.stopPropagation()
      onComplete?.()
    },
    [onComplete]
  )

  return (
    <div
      className={clsx(
        'ir-card',
        priorityClass,
        onClick && 'ir-card-clickable',
        className
      )}
      role={onClick ? 'button' : undefined}
      tabIndex={onClick ? 0 : undefined}
      onClick={onClick}
      onKeyDown={onClick ? handleKeyDown : undefined}
      {...props}
    >
      <div className="ir-card-header">
        <h3 className="ir-card-title">{title}</h3>
        <div className="ir-card-header-badges">
          {headerBadges}
          {badgeText && <span className="ir-badge">{badgeText}</span>}
        </div>
      </div>

      {description && <p className="ir-card-desc">{description}</p>}

      {(tags || actions || onComplete) && (
        <div className="ir-card-footer">
          <div className="ir-card-tags">{tags}</div>
          <div className="ir-card-actions">
            {actions}
            {!actions && onComplete && (
              <button
                type="button"
                className="ir-complete"
                onClick={handleCompleteClick}
                title="Mark complete"
              >
                <Check width={14} height={14} strokeWidth={2.5} />
              </button>
            )}
          </div>
        </div>
      )}
    </div>
  )
}
