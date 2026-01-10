import { useState, useMemo } from 'react'
import {
  IrPageWrapper,
  IrHeader,
  IrSearchInput,
  IrFilters,
  IrTabs,
  IrTab,
  IrCardGrid,
  IrCard,
  IrTag,
  IrButton,
  IrModal,
  IrFormGroup,
  IrInput,
  IrTextarea,
  IrEmpty,
  IrLoading,
  IrDatePicker,
} from '@/components/ir'
import {
  useSomedayMaybeItems,
  useSomedayMaybeCategories,
  useCreateSomedayMaybeItem,
  useUpdateSomedayMaybeItem,
  useDeleteSomedayMaybeItem,
  useConvertToAction,
} from './useSomedayMaybe'
import { AttachmentList, useSomedayMaybeAttachments } from '@/features/attachments'
import type { SomedayMaybeItemDto, CreateSomedayMaybeItemDto, UpdateSomedayMaybeItemDto } from '@/types'

export function SomedayMaybePage() {
  const [searchText, setSearchText] = useState('')
  const [selectedCategory, setSelectedCategory] = useState<string | null>(null)

  const { items: allItems, isLoading } = useSomedayMaybeItems(selectedCategory ?? undefined)
  const { categories } = useSomedayMaybeCategories()

  const items = useMemo(() => {
    if (!searchText) return allItems
    const lower = searchText.toLowerCase()
    return allItems.filter(
      (item) =>
        item.title.toLowerCase().includes(lower) ||
        item.description?.toLowerCase().includes(lower) ||
        item.category?.toLowerCase().includes(lower)
    )
  }, [allItems, searchText])
  const createItem = useCreateSomedayMaybeItem()
  const updateItem = useUpdateSomedayMaybeItem()
  const deleteItem = useDeleteSomedayMaybeItem()
  const convertToAction = useConvertToAction()

  const [showModal, setShowModal] = useState(false)
  const [editingItem, setEditingItem] = useState<SomedayMaybeItemDto | null>(null)
  const { attachments } = useSomedayMaybeAttachments(editingItem?.id)
  const [showDeleteConfirm, setShowDeleteConfirm] = useState<SomedayMaybeItemDto | null>(null)
  const [showConvertConfirm, setShowConvertConfirm] = useState<SomedayMaybeItemDto | null>(null)
  const [form, setForm] = useState({
    title: '',
    description: '',
    category: '',
    reviewDate: null as Date | null,
  })

  const categoryCounts = useMemo(() => {
    const counts: Record<string, number> = { all: items.length }
    for (const item of items) {
      const cat = item.category ?? 'Uncategorized'
      counts[cat] = (counts[cat] ?? 0) + 1
    }
    return counts
  }, [items])

  const handleOpenCreate = () => {
    setEditingItem(null)
    setForm({ title: '', description: '', category: selectedCategory ?? '', reviewDate: null })
    setShowModal(true)
  }

  const handleOpenEdit = (item: SomedayMaybeItemDto) => {
    setEditingItem(item)
    setForm({
      title: item.title,
      description: item.description ?? '',
      category: item.category ?? '',
      reviewDate: item.reviewDate ? new Date(item.reviewDate) : null,
    })
    setShowModal(true)
  }

  const handleSave = async () => {
    if (!form.title.trim()) return

    if (editingItem) {
      const dto: UpdateSomedayMaybeItemDto = {
        id: editingItem.id,
        title: form.title,
        description: form.description || undefined,
        category: form.category || undefined,
        reviewDate: form.reviewDate?.toISOString(),
      }
      await updateItem.mutateAsync(dto)
    } else {
      const dto: CreateSomedayMaybeItemDto = {
        title: form.title,
        description: form.description || undefined,
        category: form.category || undefined,
        reviewDate: form.reviewDate?.toISOString(),
      }
      await createItem.mutateAsync(dto)
    }
    setShowModal(false)
  }

  const handleDelete = async () => {
    if (showDeleteConfirm) {
      await deleteItem.mutateAsync(showDeleteConfirm.id)
      setShowDeleteConfirm(null)
    }
  }

  const handleConvert = async () => {
    if (showConvertConfirm) {
      await convertToAction.mutateAsync({ id: showConvertConfirm.id })
      setShowConvertConfirm(null)
    }
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && e.ctrlKey && form.title.trim()) {
      handleSave()
    }
  }

  const isPending = createItem.isPending || updateItem.isPending

  return (
    <IrPageWrapper>
      <IrHeader title="Someday/Maybe" subtitle={`${items.length} items`}>
        <IrButton onClick={handleOpenCreate}>New Item</IrButton>
      </IrHeader>

      <IrTabs>
        <IrTab
          label="All"
          active={selectedCategory === null}
          count={categoryCounts.all}
          onClick={() => setSelectedCategory(null)}
        />
        {categories.map((cat) => (
          <IrTab
            key={cat}
            label={cat}
            active={selectedCategory === cat}
            count={categoryCounts[cat] ?? 0}
            onClick={() => setSelectedCategory(cat)}
          />
        ))}
      </IrTabs>

      <IrFilters>
        <IrSearchInput value={searchText} onChange={setSearchText} placeholder="Search items..." />
      </IrFilters>

      {isLoading ? (
        <IrLoading text="Loading someday/maybe items..." />
      ) : items.length === 0 ? (
        <IrEmpty
          title="No Someday/Maybe Items"
          description={
            searchText || selectedCategory
              ? 'No items match your filters.'
              : "Ideas and possibilities you're not ready to commit to yet. Review during Weekly Review."
          }
          icon={
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5">
              <path d="M12 2l3.09 6.26L22 9.27l-5 4.87 1.18 6.88L12 17.77l-6.18 3.25L7 14.14 2 9.27l6.91-1.01L12 2z" />
            </svg>
          }
        >
          <IrButton onClick={handleOpenCreate}>Add First Item</IrButton>
        </IrEmpty>
      ) : (
        <IrCardGrid>
          {items.map((item) => (
            <SomedayMaybeCard
              key={item.id}
              item={item}
              onClick={() => handleOpenEdit(item)}
              onConvert={() => setShowConvertConfirm(item)}
              onDelete={() => setShowDeleteConfirm(item)}
            />
          ))}
        </IrCardGrid>
      )}

      {/* Create/Edit Modal */}
      <IrModal
        title={editingItem ? 'Edit Item' : 'Add to Someday/Maybe'}
        show={showModal}
        onClose={() => setShowModal(false)}
        size="large"
      >
        <div onKeyDown={handleKeyDown}>
          <IrFormGroup label="Title" required>
            <IrInput
              value={form.title}
              onChange={(value) => setForm((f) => ({ ...f, title: value }))}
              placeholder="What's the idea?"
              autoFocus
            />
          </IrFormGroup>

          <IrFormGroup label="Description" hint="Why are you saving this? What's the potential?">
            <IrTextarea
              value={form.description ?? ''}
              onChange={(value) => setForm((f) => ({ ...f, description: value }))}
              rows={4}
              placeholder="Notes, context, or reasons..."
            />
          </IrFormGroup>

          <IrFormGroup label="Category" hint="Group similar ideas together">
            <IrInput
              value={form.category ?? ''}
              onChange={(value) => setForm((f) => ({ ...f, category: value }))}
              placeholder="e.g., Travel, Learning, Projects"
              list="categories-list"
            />
            <datalist id="categories-list">
              {categories.map((cat) => (
                <option key={cat} value={cat} />
              ))}
            </datalist>
          </IrFormGroup>

          <IrFormGroup label="Review Date" hint="When to reconsider this idea">
            <IrDatePicker
              value={form.reviewDate}
              onChange={(date) => setForm((f) => ({ ...f, reviewDate: date }))}
            />
          </IrFormGroup>

          {editingItem && (
            <AttachmentList
              attachments={attachments}
              label="Attachments"
              somedayMaybeItemId={editingItem.id}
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

      {/* Convert Confirmation Modal */}
      <IrModal
        title="Convert to Action"
        show={!!showConvertConfirm}
        onClose={() => setShowConvertConfirm(null)}
        size="small"
      >
        <p>Convert "{showConvertConfirm?.title}" to an active action?</p>
        <p className="ir-text-muted">The item will be removed from Someday/Maybe and added to your actions list.</p>

        <div slot="footer" style={{ display: 'flex', gap: '0.5rem', justifyContent: 'flex-end', width: '100%' }}>
          <IrButton variant="secondary" onClick={() => setShowConvertConfirm(null)}>
            Cancel
          </IrButton>
          <IrButton onClick={handleConvert} disabled={convertToAction.isPending}>
            {convertToAction.isPending ? 'Converting...' : 'Convert'}
          </IrButton>
        </div>
      </IrModal>

      {/* Delete Confirmation Modal */}
      <IrModal
        title="Delete Item"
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

interface SomedayMaybeCardProps {
  item: SomedayMaybeItemDto
  onClick: () => void
  onConvert: () => void
  onDelete: () => void
}

function SomedayMaybeCard({ item, onClick, onConvert, onDelete }: SomedayMaybeCardProps) {
  const isOverdue = item.reviewDate && new Date(item.reviewDate) < new Date()

  const tags = (
    <>
      {item.category && <IrTag>{item.category}</IrTag>}
      {item.reviewDate && (
        <IrTag type="deadline">
          {isOverdue ? '⚠️ ' : ''}Review: {new Date(item.reviewDate).toLocaleDateString('en-US', { month: 'short', day: 'numeric' })}
        </IrTag>
      )}
      <IrTag>
        Added: {new Date(item.createdAt).toLocaleDateString('en-US', { month: 'short', day: 'numeric' })}
      </IrTag>
    </>
  )

  const actions = (
    <>
      <IrButton
        variant="primary"
        size="small"
        isIcon
        title="Activate"
        onClick={(e) => {
          e.stopPropagation()
          onConvert()
        }}
      >
        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
          <line x1="5" y1="12" x2="19" y2="12" />
          <polyline points="12 5 19 12 12 19" />
        </svg>
      </IrButton>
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
    </>
  )

  return (
    <IrCard
      title={item.title}
      description={item.description}
      onClick={onClick}
      tags={tags}
      actions={actions}
    />
  )
}

export default SomedayMaybePage
