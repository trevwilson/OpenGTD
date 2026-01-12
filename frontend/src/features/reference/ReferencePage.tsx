import { useState } from 'react'
import {
  IrPageWrapper,
  IrHeader,
  IrSearchInput,
  IrFilters,
  IrFilterGroup,
  IrSelect,
  IrVirtualGrid,
  IrCard,
  IrTag,
  IrButton,
  IrModal,
  IrFormGroup,
  IrInput,
  IrTextarea,
  IrEmpty,
  IrLoading,
} from '@/components/ir'
import { useReferenceItems, useTags, useCreateReferenceItem, useUpdateReferenceItem, useDeleteReferenceItem } from './useReference'
import { AttachmentList, useReferenceAttachments } from '@/features/attachments'
import type { ReferenceItemDto, CreateReferenceItemDto, UpdateReferenceItemDto } from '@/types'

export function ReferencePage() {
  const [searchText, setSearchText] = useState('')
  const [selectedTag, setSelectedTag] = useState<string | undefined>(undefined)

  const { items, isLoading } = useReferenceItems(searchText, selectedTag)
  const { tags } = useTags()
  const createItem = useCreateReferenceItem()
  const updateItem = useUpdateReferenceItem()
  const deleteItem = useDeleteReferenceItem()

  const [showModal, setShowModal] = useState(false)
  const [editingItem, setEditingItem] = useState<ReferenceItemDto | null>(null)
  const { attachments } = useReferenceAttachments(editingItem?.id)
  const [showDeleteConfirm, setShowDeleteConfirm] = useState<ReferenceItemDto | null>(null)
  const [form, setForm] = useState<CreateReferenceItemDto>({
    title: '',
    description: '',
    filePath: '',
    tags: [],
  })
  const [tagInput, setTagInput] = useState('')

  const handleOpenCreate = () => {
    setEditingItem(null)
    setForm({ title: '', description: '', filePath: '', tags: [] })
    setTagInput('')
    setShowModal(true)
  }

  const handleOpenEdit = (item: ReferenceItemDto) => {
    setEditingItem(item)
    setForm({
      title: item.title ?? '',
      description: item.description ?? '',
      filePath: item.filePath ?? '',
      tags: item.tags ?? [],
    })
    setTagInput('')
    setShowModal(true)
  }

  const handleSave = async () => {
    if (!form.title.trim()) return

    if (editingItem) {
      const dto: UpdateReferenceItemDto = {
        id: editingItem.id,
        title: form.title,
        description: form.description || undefined,
        filePath: form.filePath || undefined,
        tags: form.tags,
      }
      await updateItem.mutateAsync(dto)
    } else {
      await createItem.mutateAsync(form)
    }
    setShowModal(false)
  }

  const handleDelete = async () => {
    if (showDeleteConfirm) {
      await deleteItem.mutateAsync(showDeleteConfirm.id)
      setShowDeleteConfirm(null)
    }
  }

  const handleAddTag = () => {
    const tag = tagInput.trim()
    if (tag && !form.tags?.includes(tag)) {
      setForm((f) => ({ ...f, tags: [...(f.tags ?? []), tag] }))
      setTagInput('')
    }
  }

  const handleRemoveTag = (tag: string) => {
    setForm((f) => ({ ...f, tags: (f.tags ?? []).filter((t) => t !== tag) }))
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && e.ctrlKey && form.title.trim()) {
      handleSave()
    }
  }

  const handleTagInputKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && tagInput.trim()) {
      e.preventDefault()
      handleAddTag()
    }
  }

  const isPending = createItem.isPending || updateItem.isPending

  return (
    <IrPageWrapper>
      <IrHeader title="Reference" subtitle={`${items.length} items`}>
        <IrButton onClick={handleOpenCreate}>Add Reference</IrButton>
      </IrHeader>

      <IrFilters>
        <IrFilterGroup label="Tag">
          <IrSelect
            value={selectedTag ?? ''}
            onChange={(value) => setSelectedTag(value || undefined)}
          >
            <option value="">All tags</option>
            {tags.map((tag) => (
              <option key={tag.id} value={tag.name}>
                {tag.name} ({tag.referenceCount})
              </option>
            ))}
          </IrSelect>
        </IrFilterGroup>
        <IrSearchInput value={searchText} onChange={setSearchText} placeholder="Search reference..." />
      </IrFilters>

      {isLoading ? (
        <IrLoading text="Loading reference items..." />
      ) : items.length === 0 ? (
        <IrEmpty
          title="No Reference Items"
          description={
            searchText || selectedTag
              ? 'No items match your search.'
              : "Store useful information, links, and notes here for future reference."
          }
          icon={
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5">
              <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
              <polyline points="14 2 14 8 20 8" />
              <line x1="16" y1="13" x2="8" y2="13" />
              <line x1="16" y1="17" x2="8" y2="17" />
            </svg>
          }
        >
          <IrButton onClick={handleOpenCreate}>Add First Reference</IrButton>
        </IrEmpty>
      ) : (
        <IrVirtualGrid
          data={items}
          itemContent={(_, item) => (
            <ReferenceCard
              key={item.id}
              item={item}
              onClick={() => handleOpenEdit(item)}
              onDelete={() => setShowDeleteConfirm(item)}
            />
          )}
        />
      )}

      {/* Create/Edit Modal */}
      <IrModal
        title={editingItem ? 'Edit Reference' : 'Add Reference'}
        show={showModal}
        onClose={() => setShowModal(false)}
        size="large"
      >
        <div onKeyDown={handleKeyDown}>
          <IrFormGroup label="Title" required>
            <IrInput
              value={form.title}
              onChange={(value) => setForm((f) => ({ ...f, title: value }))}
              placeholder="What is this reference about?"
              autoFocus
            />
          </IrFormGroup>

          <IrFormGroup label="Description / Notes">
            <IrTextarea
              value={form.description ?? ''}
              onChange={(value) => setForm((f) => ({ ...f, description: value }))}
              rows={4}
              placeholder="Details, notes, or content..."
            />
          </IrFormGroup>

          <IrFormGroup label="URL">
            <IrInput
              value={form.filePath ?? ''}
              onChange={(value) => setForm((f) => ({ ...f, filePath: value }))}
              placeholder="https://..."
            />
          </IrFormGroup>

          <IrFormGroup label="Tags" hint="Press Enter to add a tag">
            <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap', marginBottom: '0.5rem' }}>
              {form.tags?.map((tag) => (
                <IrTag key={tag}>
                  {tag}
                  <button
                    className="ir-tag-remove"
                    onClick={() => handleRemoveTag(tag)}
                    style={{ marginLeft: '0.25rem', background: 'none', border: 'none', cursor: 'pointer', color: 'inherit' }}
                  >
                    ×
                  </button>
                </IrTag>
              ))}
            </div>
            <div style={{ display: 'flex', gap: '0.5rem' }}>
              <IrInput
                value={tagInput}
                onChange={setTagInput}
                onKeyDown={handleTagInputKeyDown}
                placeholder="Add tag..."
              />
              <IrButton variant="secondary" onClick={handleAddTag} disabled={!tagInput.trim()}>
                Add
              </IrButton>
            </div>
          </IrFormGroup>

          {editingItem && (
            <AttachmentList
              attachments={attachments}
              label="Attachments"
              referenceItemId={editingItem.id}
              showEmpty={false}
            />
          )}
        </div>

        <div slot="footer" style={{ display: 'flex', justifyContent: 'space-between', width: '100%', alignItems: 'center' }}>
          <span className="ir-text-muted" style={{ fontSize: '0.75rem' }}>
            <kbd className="ir-kbd">Ctrl</kbd>+<kbd className="ir-kbd">Enter</kbd> to save
          </span>
          <div style={{ display: 'flex', gap: '0.5rem' }}>
            <IrButton variant="secondary" onClick={() => setShowModal(false)}>
              Cancel
            </IrButton>
            <IrButton onClick={handleSave} disabled={!form.title.trim() || isPending}>
              {isPending ? 'Saving...' : editingItem ? 'Save' : 'Add'}
            </IrButton>
          </div>
        </div>
      </IrModal>

      {/* Delete Confirmation Modal */}
      <IrModal
        title="Delete Reference"
        show={!!showDeleteConfirm}
        onClose={() => setShowDeleteConfirm(null)}
        size="small"
      >
        <p>Are you sure you want to delete "{showDeleteConfirm?.title}"?</p>
        <p className="ir-text-muted">This cannot be undone.</p>

        <div slot="footer" style={{ display: 'flex', gap: '0.5rem', justifyContent: 'flex-end', width: '100%' }}>
          <IrButton variant="secondary" onClick={() => setShowDeleteConfirm(null)}>
            Cancel
          </IrButton>
          <IrButton variant="danger" onClick={handleDelete} disabled={deleteItem.isPending}>
            {deleteItem.isPending ? 'Deleting...' : 'Delete'}
          </IrButton>
        </div>
      </IrModal>
    </IrPageWrapper>
  )
}

interface ReferenceCardProps {
  item: ReferenceItemDto
  onClick: () => void
  onDelete: () => void
}

function ReferenceCard({ item, onClick, onDelete }: ReferenceCardProps) {
  const tags = (
    <>
      {item.filePath && (
        <IrTag>
          <a
            href={item.filePath}
            target="_blank"
            rel="noopener noreferrer"
            onClick={(e) => e.stopPropagation()}
            style={{ color: 'inherit', textDecoration: 'none' }}
          >
            🔗 {(() => {
              try {
                const url = new URL(item.filePath)
                return url.hostname.replace(/^www\./, '')
              } catch {
                return item.filePath.length > 30 ? item.filePath.slice(0, 30) + '...' : item.filePath
              }
            })()}
          </a>
        </IrTag>
      )}
      {item.tags?.map((tag) => (
        <IrTag key={tag}>{tag}</IrTag>
      ))}
    </>
  )

  const actions = (
    <IrButton
      variant="ghost"
      size="small"
      isIcon
      title="Delete"
      onClick={(e) => {
        e.stopPropagation()
        onDelete()
      }}
    >
      <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <polyline points="3 6 5 6 21 6" />
        <path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2" />
      </svg>
    </IrButton>
  )

  return (
    <IrCard
      title={item.title ?? ''}
      description={item.description ?? undefined}
      onClick={onClick}
      tags={tags}
      actions={actions}
    />
  )
}

export default ReferencePage
