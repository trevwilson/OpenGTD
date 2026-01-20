import { contextBridge, ipcRenderer } from 'electron'

// Expose protected methods that allow the renderer process to use
// the ipcRenderer without exposing the entire object.
// Type declaration for the renderer is in src/lib/electron.ts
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

  // Auth methods for OAuth flow
  auth: {
    startOAuth: (): Promise<{ success: boolean; token?: string; userId?: string | null; error?: string }> =>
      ipcRenderer.invoke('auth:start-oauth'),
    getToken: (): Promise<string | null> => ipcRenderer.invoke('auth:get-token'),
    getUserId: (): Promise<string | null> => ipcRenderer.invoke('auth:get-user-id'),
    isAuthenticated: (): Promise<boolean> => ipcRenderer.invoke('auth:is-authenticated'),
    signOut: (): Promise<{ success: boolean }> => ipcRenderer.invoke('auth:sign-out'),
  },
})
