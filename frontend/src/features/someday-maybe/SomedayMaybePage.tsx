import { useState, useMemo } from 'react'
import {
  IrPageWrapper,
  IrHeader,
  IrSearchInput,
  IrFilters,
  IrFilterGroup,
  IrSelect,
  IrTabs,
  IrTab,
  IrVirtualGrid,
  IrCard,
  IrBadge,
  IrTag,
  IrButton,
  IrModal,
  IrFormGroup,
  IrInput,
  IrTextarea,
  IrCheckbox,
  IrAlert,
  IrEmpty,
  IrLoading,
  IrDatePicker,
} from '@/components/ir'
import {
  useSomedayMaybeItems,
  useSomedayMaybeItemsDueForReview,
  useSomedayMaybeCategories,
  useCreateSomedayMaybeItem,
  useUpdateSomedayMaybeItem,
  useDeleteSomedayMaybeItem,
  useConvertToAction,
} from './useSomedayMaybe'
import { useActiveContexts } from '@/features/contexts'
import { useActiveProjects } from '@/features/projects'
import { AttachmentList, useSomedayMaybeAttachments } from '@/features/attachments'
import type { SomedayMaybeItemDto, CreateSomedayMaybeItemDto, UpdateSomedayMaybeItemDto } from '@/types'
import { Priority, EnergyLevel } from '@/types'

type ViewMode = 'all' | 'due-for-review'

export function SomedayMaybePage() {
  const [searchText, setSearchText] = useState('')
  const [selectedCategory, setSelectedCategory] = useState<string>('')
  const [viewMode, setViewMode] = useState<ViewMode>('all')

  const { items: allItems, isLoading: isLoadingAll } = useSomedayMaybeItems()
  const { items: itemsDueForReview, isLoading: isLoadingDue } = useSomedayMaybeItemsDueForReview()
  const { categories } = useSomedayMaybeCategories()

  const isLoading = isLoadingAll || isLoadingDue

  // Apply filters based on view mode, category, and search
  const filteredItems = useMemo(() => {
    let items = viewMode === 'due-for-review' ? itemsDueForReview : allItems

    // Filter by category
    if (selectedCategory) {
      items = items.filter((item) => item.category === selectedCategory)
    }

    // Filter by search text
    if (searchText) {
      const lower = searchText.toLowerCase()
      items = items.filter(
        (item) =>
          item.title?.toLowerCase().includes(lower) ||
          item.description?.toLowerCase().includes(lower) ||
          item.category?.toLowerCase().includes(lower)
      )
    }

    return items
  }, [allItems, itemsDueForReview, viewMode, selectedCategory, searchText])

  const createItem = useCreateSomedayMaybeItem()
  const updateItem = useUpdateSomedayMaybeItem()
  const deleteItem = useDeleteSomedayMaybeItem()
  const convertToAction = useConvertToAction()

  // For convert modal
  const { contexts } = useActiveContexts()
  const { projects } = useActiveProjects()

  const [showModal, setShowModal] = useState(false)
  const [editingItem, setEditingItem] = useState<SomedayMaybeItemDto | null>(null)
  const { attachments } = useSomedayMaybeAttachments(editingItem?.id)
  const [showDeleteConfirm, setShowDeleteConfirm] = useState<SomedayMaybeItemDto | null>(null)
  const [showConvertModal, setShowConvertModal] = useState<SomedayMaybeItemDto | null>(null)
  const [form, setForm] = useState({
    title: '',
    description: '',
    category: '',
    reviewDate: null as Date | null,
  })
  const [convertForm, setConvertForm] = useState({
    contextId: '',
    projectId: '',
    priority: Priority.None,
    energyLevel: '' as '' | EnergyLevel,
    estimatedMinutes: '' as '' | number,
    isNextAction: true,
    startDate: null as Date | null,
    dueDate: null as Date | null,
    deadline: null as Date | null,
  })

  const handleOpenCreate = () => {
    setEditingItem(null)
    setForm({ title: '', description: '', category: selectedCategory, reviewDate: null })
    setShowModal(true)
  }

  const handleOpenEdit = (item: SomedayMaybeItemDto) => {
    setEditingItem(item)
    setForm({
      title: item.title ?? '',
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

  const handleOpenConvertModal = (item: SomedayMaybeItemDto) => {
    setShowConvertModal(item)
    setConvertForm({
      contextId: '',
      projectId: '',
      priority: Priority.None,
      energyLevel: '',
      estimatedMinutes: '',
      isNextAction: true,
      startDate: null,
      dueDate: null,
      deadline: null,
    })
  }

  const handleConvert = async () => {
    if (showConvertModal) {
      await convertToAction.mutateAsync({
        id: showConvertModal.id,
        actionData: {
          contextId: convertForm.contextId || undefined,
          projectId: convertForm.projectId || undefined,
          priority: convertForm.priority,
          energyLevel: convertForm.energyLevel || undefined,
          estimatedMinutes: convertForm.estimatedMinutes || undefined,
          isNextAction: convertForm.isNextAction,
          startDate: convertForm.startDate?.toISOString(),
          dueDate: convertForm.dueDate?.toISOString(),
          deadline: convertForm.deadline?.toISOString(),
        },
      })
      setShowConvertModal(null)
    }
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && e.ctrlKey && form.title.trim()) {
      handleSave()
    }
  }

  const handleConvertKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && e.ctrlKey) {
      handleConvert()
    }
  }

  const isPending = createItem.isPending || updateItem.isPending

  const getEmptyDescription = () => {
    if (viewMode === 'due-for-review') {
      return 'No items are due for review right now. Great job staying on top of things!'
    }
    if (selectedCategory) {
      return `No items found in category "${selectedCategory}". Try selecting a different category.`
    }
    return 'Your Someday/Maybe list is empty. Items you defer during inbox processing will appear here.'
  }

  return (
    <IrPageWrapper>
      <IrHeader title="Someday/Maybe" subtitle={`${filteredItems.length} items`}>
        <IrButton onClick={handleOpenCreate}>New Item</IrButton>
      </IrHeader>

      {/* View Mode Tabs */}
      <IrTabs>
        <IrTab
          label="All"
          active={viewMode === 'all'}
          count={allItems.length}
          onClick={() => setViewMode('all')}
        />
        <IrTab
          label="Due for Review"
          active={viewMode === 'due-for-review'}
          count={itemsDueForReview.length}
          onClick={() => setViewMode('due-for-review')}
        />
      </IrTabs>

      {/* Filters */}
      <IrFilters>
        <IrFilterGroup label="Category">
          <IrSelect value={selectedCategory} onChange={setSelectedCategory}>
            <option value="">All Categories</option>
            {categories.map((cat) => (
              <option key={cat} value={cat}>{cat}</option>
            ))}
          </IrSelect>
        </IrFilterGroup>
        <IrSearchInput value={searchText} onChange={setSearchText} placeholder="Search items..." />
      </IrFilters>

      {isLoading ? (
        <IrLoading text="Loading items..." />
      ) : filteredItems.length === 0 ? (
        <IrEmpty
          title="No Items Found"
          description={getEmptyDescription()}
          icon={
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5">
              <circle cx="12" cy="12" r="10" />
              <path d="M8 15h8" />
              <path d="M9 9h.01" />
              <path d="M15 9h.01" />
            </svg>
          }
        >
          {viewMode === 'due-for-review' ? (
            <IrButton variant="secondary" onClick={() => setViewMode('all')}>View All Items</IrButton>
          ) : (
            <IrButton onClick={handleOpenCreate}>Add First Item</IrButton>
          )}
        </IrEmpty>
      ) : (
        <IrVirtualGrid
          data={filteredItems}
          itemContent={(_, item) => (
            <SomedayMaybeCard
              key={item.id}
              item={item}
              onClick={() => handleOpenEdit(item)}
              onConvert={() => handleOpenConvertModal(item)}
              onDelete={() => setShowDeleteConfirm(item)}
            />
          )}
        />
      )}

      {/* Create/Edit Modal */}
      <IrModal
        title={editingItem ? 'Edit Someday/Maybe Item' : 'New Someday/Maybe Item'}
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
              {isPending ? 'Saving...' : editingItem ? 'Save Changes' : 'Create Item'}
            </IrButton>
          </div>
        </div>
      </IrModal>

      {/* Convert to Action Modal */}
      <IrModal
        title="Convert to Action"
        show={!!showConvertModal}
        onClose={() => setShowConvertModal(null)}
        size="large"
      >
        <div onKeyDown={handleConvertKeyDown}>
          <IrAlert variant="info">
            Converting "<strong>{showConvertModal?.title}</strong>" to an action item.
            The original someday/maybe item will be deleted.
          </IrAlert>

          <div className="ir-filters" style={{ marginBottom: '1.25rem', marginTop: '1.25rem' }}>
            <IrFilterGroup label="Context">
              <IrSelect
                value={convertForm.contextId}
                onChange={(value) => setConvertForm((f) => ({ ...f, contextId: value }))}
              >
                <option value="">No Context</option>
                {contexts.map((ctx) => (
                  <option key={ctx.id} value={ctx.id}>{ctx.displayName}</option>
                ))}
              </IrSelect>
            </IrFilterGroup>
            <IrFilterGroup label="Project">
              <IrSelect
                value={convertForm.projectId}
                onChange={(value) => setConvertForm((f) => ({ ...f, projectId: value }))}
              >
                <option value="">No Project</option>
                {projects.map((proj) => (
                  <option key={proj.id} value={proj.id}>{proj.title}</option>
                ))}
              </IrSelect>
            </IrFilterGroup>
          </div>

          <div className="ir-filters" style={{ marginBottom: '1.25rem' }}>
            <IrFilterGroup label="Priority">
              <IrSelect
                value={String(convertForm.priority)}
                onChange={(value) => setConvertForm((f) => ({ ...f, priority: Number(value) as Priority }))}
              >
                <option value={String(Priority.None)}>None</option>
                <option value={String(Priority.Low)}>Low</option>
                <option value={String(Priority.Normal)}>Normal</option>
                <option value={String(Priority.High)}>High</option>
                <option value={String(Priority.Urgent)}>Urgent</option>
              </IrSelect>
            </IrFilterGroup>
            <IrFilterGroup label="Energy">
              <IrSelect
                value={convertForm.energyLevel === '' ? '' : String(convertForm.energyLevel)}
                onChange={(value) => setConvertForm((f) => ({ ...f, energyLevel: value === '' ? '' : Number(value) as EnergyLevel }))}
              >
                <option value="">Any Energy</option>
                <option value={String(EnergyLevel.Low)}>Low</option>
                <option value={String(EnergyLevel.Medium)}>Medium</option>
                <option value={String(EnergyLevel.High)}>High</option>
              </IrSelect>
            </IrFilterGroup>
          </div>

          <IrFormGroup label="Time (minutes)">
            <IrInput
              type="number"
              value={convertForm.estimatedMinutes === '' ? '' : String(convertForm.estimatedMinutes)}
              onChange={(value) => setConvertForm((f) => ({ ...f, estimatedMinutes: value === '' ? '' : Number(value) }))}
              style={{ maxWidth: '120px' }}
            />
          </IrFormGroup>

          <IrCheckbox
            checked={convertForm.isNextAction}
            onChange={(checked) => setConvertForm((f) => ({ ...f, isNextAction: checked }))}
            label="Mark as Next Action"
          />

          <div className="ir-filters" style={{ marginBottom: '1.25rem', marginTop: '1.25rem' }}>
            <IrFilterGroup label="Start">
              <IrDatePicker
                value={convertForm.startDate}
                onChange={(date) => setConvertForm((f) => ({ ...f, startDate: date }))}
              />
            </IrFilterGroup>
            <IrFilterGroup label="Due">
              <IrDatePicker
                value={convertForm.dueDate}
                onChange={(date) => setConvertForm((f) => ({ ...f, dueDate: date }))}
              />
            </IrFilterGroup>
            <IrFilterGroup label="Deadline">
              <IrDatePicker
                value={convertForm.deadline}
                onChange={(date) => setConvertForm((f) => ({ ...f, deadline: date }))}
              />
            </IrFilterGroup>
          </div>
        </div>

        <div slot="footer" style={{ display: 'flex', justifyContent: 'space-between', width: '100%', alignItems: 'center' }}>
          <span className="ir-text-muted" style={{ fontSize: '0.75rem' }}>
            <kbd className="ir-kbd">Ctrl</kbd>+<kbd className="ir-kbd">Enter</kbd> to convert
          </span>
          <div style={{ display: 'flex', gap: '0.5rem' }}>
            <IrButton variant="secondary" onClick={() => setShowConvertModal(null)}>
              Cancel
            </IrButton>
            <IrButton variant="success" onClick={handleConvert} disabled={convertToAction.isPending}>
              {convertToAction.isPending ? 'Converting...' : 'Convert to Action'}
            </IrButton>
          </div>
        </div>
      </IrModal>

      {/* Delete Confirmation Modal */}
      <IrModal
        title="Delete Someday/Maybe Item"
        show={!!showDeleteConfirm}
        onClose={() => setShowDeleteConfirm(null)}
        size="small"
      >
        <p>Are you sure you want to delete "<strong>{showDeleteConfirm?.title}</strong>"?</p>
        <p className="ir-text-muted">This action cannot be undone.</p>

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
  // Calculate review date status
  const getReviewDateInfo = () => {
    if (!item.reviewDate) return null
    const reviewDate = new Date(item.reviewDate)
    const today = new Date()
    today.setHours(0, 0, 0, 0)
    const reviewDay = new Date(reviewDate)
    reviewDay.setHours(0, 0, 0, 0)
    const sevenDaysFromNow = new Date(today)
    sevenDaysFromNow.setDate(sevenDaysFromNow.getDate() + 7)

    const isOverdue = reviewDay < today
    const isDueSoon = !isOverdue && reviewDay <= sevenDaysFromNow
    const dateStr = reviewDate.toLocaleDateString('en-US', { month: 'short', day: 'numeric' })

    return {
      isOverdue,
      isDueSoon,
      prefix: isOverdue ? 'Overdue: ' : isDueSoon ? 'Due soon: ' : 'Review: ',
      dateStr,
    }
  }

  const reviewInfo = getReviewDateInfo()

  const headerBadges = item.category ? (
    <IrBadge variant="neutral">{item.category}</IrBadge>
  ) : null

  const tags = (
    <>
      {reviewInfo && (
        <IrTag type={reviewInfo.isOverdue ? 'deadline' : 'default'}>
          {reviewInfo.prefix}{reviewInfo.dateStr}
        </IrTag>
      )}
      <IrTag>
        Added {new Date(item.createdAt).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })}
      </IrTag>
    </>
  )

  const actions = (
    <>
      <IrButton
        variant="ghost"
        size="small"
        isIcon
        className="ir-btn-success-hover"
        title="Convert to Action"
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
      title={item.title ?? ''}
      description={item.description ?? undefined}
      onClick={onClick}
      headerBadges={headerBadges}
      tags={tags}
      actions={actions}
    />
  )
}

export default SomedayMaybePage
