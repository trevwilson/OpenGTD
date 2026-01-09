import { RouterProvider } from 'react-router-dom'
import { router } from './router'
import { PowerSyncProvider } from './lib/powersync'

function App() {
  return (
    <PowerSyncProvider>
      <RouterProvider router={router} />
    </PowerSyncProvider>
  )
}

export default App
