import { useState, useMemo } from 'react'
import {
  IrPageWrapper,
  IrHeader,
  IrSearchInput,
  IrFilters,
  IrCardGrid,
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
  IrTabs,
  IrTab,
} from '@/components/ir'
import { useContexts, useCreateContext, useUpdateContext, useDeleteContext } from './useContexts'
import type { ContextDto, CreateContextDto, UpdateContextDto } from '@/types'

export function ContextsPage() {
  const { contexts, isLoading } = useContexts()
  const createContext = useCreateContext()
  const updateContext = useUpdateContext()
  const deleteContext = useDeleteContext()

  const [searchText, setSearchText] = useState('')
  // null = all, false = active only, true = inactive only (matches Blazor naming)
  const [showInactive, setShowInactive] = useState<boolean | null>(null)
  const [showModal, setShowModal] = useState(false)
  const [editingContext, setEditingContext] = useState<ContextDto | null>(null)
  const [showDeleteConfirm, setShowDeleteConfirm] = useState<ContextDto | null>(null)
  const [form, setForm] = useState<CreateContextDto & { isActive: boolean; sortOrder: number }>({
    name: '',
    displayName: '',
    description: '',
    icon: '',
    isActive: true,
    sortOrder: 0,
  })

  const filteredContexts = useMemo(() => {
    let result = contexts

    // Filter by active/inactive status
    if (showInactive === false) {
      result = result.filter((c) => c.isActive)
    } else if (showInactive === true) {
      result = result.filter((c) => !c.isActive)
    }

    if (searchText) {
      const lower = searchText.toLowerCase()
      result = result.filter(
        (c) =>
          c.name.toLowerCase().includes(lower) ||
          c.displayName.toLowerCase().includes(lower) ||
          c.description?.toLowerCase().includes(lower)
      )
    }

    return result
  }, [contexts, showInactive, searchText])

  const activeCount = contexts.filter((c) => c.isActive).length
  const inactiveCount = contexts.length - activeCount

  const handleOpenCreate = () => {
    setEditingContext(null)
    setForm({
      name: '',
      displayName: '',
      description: '',
      icon: '',
      isActive: true,
      sortOrder: contexts.length,
    })
    setShowModal(true)
  }

  const handleOpenEdit = (context: ContextDto) => {
    setEditingContext(context)
    setForm({
      name: context.name,
      displayName: context.displayName,
      description: context.description ?? '',
      icon: context.icon ?? '',
      isActive: context.isActive,
      sortOrder: context.sortOrder ?? 0,
    })
    setShowModal(true)
  }

  const handleSave = async () => {
    if (!form.name.trim()) return

    if (editingContext) {
      const dto: UpdateContextDto = {
        id: editingContext.id,
        name: form.name,
        displayName: form.displayName || form.name,
        description: form.description || undefined,
        icon: form.icon || undefined,
        isActive: form.isActive,
        sortOrder: form.sortOrder,
      }
      await updateContext.mutateAsync(dto)
    } else {
      const dto: CreateContextDto = {
        name: form.name,
        displayName: form.displayName || form.name,
        description: form.description || undefined,
        icon: form.icon || undefined,
      }
      await createContext.mutateAsync(dto)
    }
    setShowModal(false)
  }

  const handleDelete = async () => {
    if (showDeleteConfirm) {
      await deleteContext.mutateAsync(showDeleteConfirm.id)
      setShowDeleteConfirm(null)
    }
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && e.ctrlKey && form.name.trim()) {
      handleSave()
    }
  }

  const isPending = createContext.isPending || updateContext.isPending

  return (
    <IrPageWrapper>
      <IrHeader title="Contexts" subtitle={`${contexts.length} contexts`}>
        <IrButton onClick={handleOpenCreate}>New Context</IrButton>
      </IrHeader>

      {/* Status Tabs */}
      <IrTabs>
        <IrTab label="All" active={showInactive === null} count={contexts.length} onClick={() => setShowInactive(null)} />
        <IrTab label="Active" active={showInactive === false} count={activeCount} onClick={() => setShowInactive(false)} />
        <IrTab label="Inactive" active={showInactive === true} count={inactiveCount} onClick={() => setShowInactive(true)} />
      </IrTabs>

      <IrFilters>
        <IrSearchInput value={searchText} onChange={setSearchText} placeholder="Search contexts..." />
      </IrFilters>

      {isLoading ? (
        <IrLoading text="Loading contexts..." />
      ) : filteredContexts.length === 0 ? (
        <IrEmpty
          title="No Contexts Found"
          description={
            showInactive !== null
              ? `No ${showInactive ? 'inactive' : 'active'} contexts.`
              : contexts.length === 0
                ? "You haven't created any contexts yet. Contexts help you filter tasks based on where you are or what tools you have available."
                : 'No contexts match your search.'
          }
          icon={
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5">
              <circle cx="12" cy="12" r="10" />
              <path d="M12 16v-4" />
              <path d="M12 8h.01" />
            </svg>
          }
        >
          <IrButton onClick={handleOpenCreate}>Create First Context</IrButton>
        </IrEmpty>
      ) : (
        <IrCardGrid className="ir-grid-contexts">
          {filteredContexts.map((context) => (
            <ContextCard
              key={context.id}
              context={context}
              onClick={() => handleOpenEdit(context)}
              onDelete={() => setShowDeleteConfirm(context)}
            />
          ))}
        </IrCardGrid>
      )}

      {/* Create/Edit Modal */}
      <IrModal
        title={editingContext ? 'Edit Context' : 'Create Context'}
        show={showModal}
        onClose={() => setShowModal(false)}
        size="medium"
      >
        <div onKeyDown={handleKeyDown}>
          <IrFormGroup label="Name" required hint="Short identifier (e.g., 'phone', 'computer')">
            <IrInput
              value={form.name}
              onChange={(value) => setForm((f) => ({ ...f, name: value }))}
              placeholder="e.g., phone"
              autoFocus
            />
          </IrFormGroup>

          <IrFormGroup label="Display Name" hint="Human-readable name (e.g., '@Phone')">
            <IrInput
              value={form.displayName}
              onChange={(value) => setForm((f) => ({ ...f, displayName: value }))}
              placeholder={`@${form.name || 'Context'}`}
            />
          </IrFormGroup>

          <IrFormGroup label="Description">
            <IrTextarea
              value={form.description}
              onChange={(value) => setForm((f) => ({ ...f, description: value }))}
              rows={2}
              placeholder="When/where to use this context..."
            />
          </IrFormGroup>

          <IrFormGroup label="Icon" hint="Emoji or icon name">
            <IrInput
              value={form.icon}
              onChange={(value) => setForm((f) => ({ ...f, icon: value }))}
              placeholder="e.g., phone"
            />
          </IrFormGroup>

          {editingContext && (
            <IrCheckbox
              checked={form.isActive}
              onChange={(checked) => setForm((f) => ({ ...f, isActive: checked }))}
              label="Active (visible in action forms)"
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
            <IrButton onClick={handleSave} disabled={!form.name.trim() || isPending}>
              {isPending ? 'Saving...' : editingContext ? 'Save' : 'Create'}
            </IrButton>
          </div>
        </div>
      </IrModal>

      {/* Delete Confirmation Modal */}
      <IrModal
        title="Delete Context"
        show={!!showDeleteConfirm}
        onClose={() => setShowDeleteConfirm(null)}
        size="small"
      >
        <p>Are you sure you want to delete the context <strong>{showDeleteConfirm?.displayName}</strong>?</p>
        {showDeleteConfirm && showDeleteConfirm.activeActionCount > 0 && (
          <IrAlert variant="warning" title="Warning">
            This context is used by <strong>{showDeleteConfirm.activeActionCount}</strong> action{showDeleteConfirm.activeActionCount !== 1 ? 's' : ''}.
            Their context will be cleared when you delete this.
          </IrAlert>
        )}

        <div slot="footer" style={{ display: 'flex', gap: '0.5rem', justifyContent: 'flex-end', width: '100%' }}>
          <IrButton variant="secondary" onClick={() => setShowDeleteConfirm(null)}>
            Cancel
          </IrButton>
          <IrButton variant="danger" onClick={handleDelete} disabled={deleteContext.isPending}>
            {deleteContext.isPending ? 'Deleting...' : 'Delete'}
          </IrButton>
        </div>
      </IrModal>
    </IrPageWrapper>
  )
}

interface ContextCardProps {
  context: ContextDto
  onClick: () => void
  onDelete: () => void
}

function ContextCard({ context, onClick, onDelete }: ContextCardProps) {
  const headerBadges = (
    <IrBadge variant={context.isActive ? 'success' : 'neutral'}>
      {context.isActive ? 'Active' : 'Inactive'}
    </IrBadge>
  )

  const tags = context.activeActionCount > 0 ? (
    <IrTag>{context.activeActionCount} action{context.activeActionCount !== 1 ? 's' : ''}</IrTag>
  ) : null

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
      title={context.icon ? `${context.icon} ${context.displayName}` : context.displayName}
      description={context.description ?? undefined}
      onClick={onClick}
      headerBadges={headerBadges}
      tags={tags}
      actions={actions}
    />
  )
}

export default ContextsPage
