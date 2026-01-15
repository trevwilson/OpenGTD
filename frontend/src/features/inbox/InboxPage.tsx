import { useState, useMemo } from 'react'
import { useNavigate } from 'react-router'
import {
  IrPageWrapper,
  IrHeader,
  IrFilters,
  IrSearchInput,
  IrVirtualGrid,
  IrBadge,
  IrTag,
  IrButton,
  IrEmpty,
  IrLoading,
} from '@/components/ir'
import { QuickCaptureInput } from '@/components/shared/QuickCaptureInput'
import type { InboxItem } from '@/types'
import { InboxItemType } from '@/types'
import { useInboxItems, useDeleteInboxItem } from './useInbox'

function getTypeLabel(type: InboxItemType): string {
  switch (type) {
    case InboxItemType.FileReference:
      return 'File'
    case InboxItemType.Link:
      return 'Link'
    case InboxItemType.Email:
      return 'Email'
    default:
      return 'Note'
  }
}

function getBadgeVariant(type: InboxItemType): 'info' | 'success' | 'warning' | 'neutral' {
  switch (type) {
    case InboxItemType.FileReference:
      return 'success'
    case InboxItemType.Link:
      return 'info'
    case InboxItemType.Email:
      return 'warning'
    default:
      return 'neutral'
  }
}

function formatDate(dateStr: string): string {
  const date = new Date(dateStr)
  const now = new Date()
  const diff = now.getTime() - date.getTime()
  const days = Math.floor(diff / (1000 * 60 * 60 * 24))

  if (days === 0) {
    return 'Today'
  } else if (days === 1) {
    return 'Yesterday'
  } else if (days < 7) {
    return `${days} days ago`
  } else {
    return date.toLocaleDateString('en-US', { month: 'short', day: 'numeric' })
  }
}

export function InboxPage() {
  const navigate = useNavigate()
  const { items, isLoading, error } = useInboxItems()
  const deleteItem = useDeleteInboxItem()
  const [searchText, setSearchText] = useState('')

  const filteredItems = useMemo(() => {
    let result = items
    if (searchText) {
      const lower = searchText.toLowerCase()
      result = items.filter(
        (item) =>
          item.title.toLowerCase().includes(lower) ||
          item.description?.toLowerCase().includes(lower)
      )
    }
    return result.sort((a, b) => new Date(b.capturedAt).getTime() - new Date(a.capturedAt).getTime())
  }, [items, searchText])

  const handleProcess = (id: string) => {
    void navigate(`/process/${id}`)
  }

  const handleDelete = async (id: string, e: React.MouseEvent) => {
    e.stopPropagation()
    if (confirm('Delete this inbox item?')) {
      await deleteItem.mutateAsync(id)
    }
  }

  if (error) {
    return (
      <IrPageWrapper>
        <IrEmpty
          title="Error Loading Inbox"
          description={error instanceof Error ? error.message : 'Unknown error'}
        />
      </IrPageWrapper>
    )
  }

  return (
    <IrPageWrapper>
      <IrHeader title="Inbox" count={filteredItems.length}>
        {items.length > 0 && (
          <IrButton onClick={() => navigate('/process')}>Process All</IrButton>
        )}
      </IrHeader>

      <IrFilters>
        <IrSearchInput
          value={searchText}
          onChange={setSearchText}
          placeholder="Search inbox..."
        />
      </IrFilters>

      <QuickCaptureInput />

      {isLoading ? (
        <IrLoading text="Fetching inbox items..." />
      ) : filteredItems.length === 0 ? (
        <IrEmpty
          title="Inbox Zero"
          description="Nothing to process - you're all caught up!"
          icon={
            <svg
              width="32"
              height="32"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.5"
            >
              <path d="M22 11.08V12a10 10 0 1 1-5.93-9.14" />
              <polyline points="22 4 12 14.01 9 11.01" />
            </svg>
          }
        />
      ) : (
        <IrVirtualGrid
          className="ir-grid-inbox"
          data={filteredItems}
          itemContent={(_, item) => (
            <InboxCard
              key={item.id}
              item={item}
              onProcess={handleProcess}
              onDelete={handleDelete}
            />
          )}
        />
      )}
    </IrPageWrapper>
  )
}

interface InboxCardProps {
  item: InboxItem
  onProcess: (id: string) => void
  onDelete: (id: string, e: React.MouseEvent) => void
}

function InboxCard({ item, onProcess, onDelete }: InboxCardProps) {
  return (
    <div
      className="ir-card ir-inbox-card"
      onClick={() => onProcess(item.id)}
      onKeyDown={(e) => e.key === 'Enter' && onProcess(item.id)}
      role="button"
      tabIndex={0}
    >
      <div className="ir-card-header">
        <h3 className="ir-card-title">{item.title}</h3>
        {item.attachmentCount > 0 && (
          <span className="ir-attachment-indicator" title={`${item.attachmentCount} attachment(s)`}>
            {item.attachmentCount}
          </span>
        )}
        <IrBadge variant={getBadgeVariant(item.type)}>{getTypeLabel(item.type)}</IrBadge>
      </div>
      <div className="ir-card-footer">
        <div className="ir-card-tags">
          <IrTag>{formatDate(item.capturedAt)}</IrTag>
          {item.sourcePath && <IrTag>{item.sourcePath}</IrTag>}
        </div>
        <div className="ir-inbox-actions">
          <button
            type="button"
            className="ir-btn ir-btn-ghost ir-btn-sm ir-btn-icon"
            onClick={(e) => {
              e.stopPropagation()
              onProcess(item.id)
            }}
            title="Process"
          >
            <svg
              width="14"
              height="14"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="2"
              strokeLinecap="round"
              strokeLinejoin="round"
            >
              <line x1="5" y1="12" x2="19" y2="12" />
              <polyline points="12 5 19 12 12 19" />
            </svg>
          </button>
          <button
            type="button"
            className="ir-btn ir-btn-ghost ir-btn-sm ir-btn-icon"
            onClick={(e) => onDelete(item.id, e)}
            title="Delete"
          >
            <svg
              width="14"
              height="14"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="2"
              strokeLinecap="round"
              strokeLinejoin="round"
            >
              <polyline points="3 6 5 6 21 6" />
              <path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2" />
            </svg>
          </button>
        </div>
      </div>
    </div>
  )
}

export default InboxPage
