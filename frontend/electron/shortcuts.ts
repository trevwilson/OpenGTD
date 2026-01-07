import { globalShortcut } from 'electron'

interface ShortcutCallbacks {
  onQuickCapture: () => void
}

let registeredCallbacks: ShortcutCallbacks | null = null

export function registerGlobalShortcuts(callbacks: ShortcutCallbacks): void {
  registeredCallbacks = callbacks

  // Quick capture shortcut - Ctrl+Shift+Space (Windows/Linux) or Cmd+Shift+Space (Mac)
  const registered = globalShortcut.register('CmdOrCtrl+Shift+Space', () => {
    callbacks.onQuickCapture()
  })

  if (!registered) {
    console.warn('Failed to register quick capture shortcut (CmdOrCtrl+Shift+Space)')
  }

  // Alternative shortcut in case the primary is taken
  globalShortcut.register('CmdOrCtrl+Alt+G', () => {
    callbacks.onQuickCapture()
  })
}

export function unregisterGlobalShortcuts(): void {
  globalShortcut.unregisterAll()
  registeredCallbacks = null
}

export function isQuickCaptureShortcutRegistered(): boolean {
  return globalShortcut.isRegistered('CmdOrCtrl+Shift+Space')
}
