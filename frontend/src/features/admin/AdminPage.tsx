import { IrPageWrapper, IrHeader, IrEmpty } from '@/components/ir'

export function AdminPage() {
  return (
    <IrPageWrapper>
      <IrHeader title="Admin" />
      <IrEmpty
        title="Coming Soon"
        description="Admin settings will be implemented later."
      />
    </IrPageWrapper>
  )
}

export default AdminPage
