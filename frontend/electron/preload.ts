import { contextBridge, ipcRenderer } from 'electron'

// Expose protected methods that allow the renderer process to use
// the ipcRenderer without exposing the entire object
contextBridge.exposeInMainWorld('electronAPI', {
  // Set the badge count for the app icon / tray
  setBadgeCount: (count: number) => ipcRenderer.send('set-badge-count', count),

  // Minimize the main window to system tray
  minimizeToTray: () => ipcRenderer.send('minimize-to-tray'),

  // Close the quick capture window
  closeQuickCapture: () => ipcRenderer.send('close-quick-capture'),

  // Get the current platform
  getPlatform: (): Promise<NodeJS.Platform> => ipcRenderer.invoke('get-platform'),

  // Listen for quick capture events from main process
  onQuickCapture: (callback: () => void) => {
    ipcRenderer.on('quick-capture', callback)
    return () => {
      ipcRenderer.removeListener('quick-capture', callback)
    }
  },

  // Check if running in Electron
  isElectron: true,
})

// Type declaration for the exposed API
declare global {
  interface Window {
    electronAPI?: {
      setBadgeCount: (count: number) => void
      minimizeToTray: () => void
      closeQuickCapture: () => void
      getPlatform: () => Promise<NodeJS.Platform>
      onQuickCapture: (callback: () => void) => () => void
      isElectron: boolean
    }
  }
}
