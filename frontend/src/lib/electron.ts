/**
 * Electron integration utilities.
 * These are no-ops when running in browser, but work when running in Electron.
 */

/**
 * Check if running in Electron environment.
 */
export function isElectron(): boolean {
  return window.electronAPI?.isElectron === true
}

/**
 * Set the badge count on the app icon / system tray.
 * No-op when not running in Electron.
 */
export function setBadgeCount(count: number): void {
  window.electronAPI?.setBadgeCount(count)
}

/**
 * Minimize the main window to system tray.
 * No-op when not running in Electron.
 */
export function minimizeToTray(): void {
  window.electronAPI?.minimizeToTray()
}

/**
 * Close the quick capture popup window.
 * No-op when not running in Electron.
 */
export function closeQuickCapture(): void {
  window.electronAPI?.closeQuickCapture()
}

/**
 * Platform type (subset of NodeJS.Platform).
 */
export type Platform = 'darwin' | 'win32' | 'linux' | string

/**
 * Get the current platform.
 * Returns undefined when not running in Electron.
 */
export async function getPlatform(): Promise<Platform | undefined> {
  return window.electronAPI?.getPlatform()
}

// Global type declaration for the Electron API
declare global {
  interface Window {
    electronAPI?: {
      setBadgeCount: (count: number) => void
      minimizeToTray: () => void
      closeQuickCapture: () => void
      getPlatform: () => Promise<Platform>
      onQuickCapture: (callback: () => void) => () => void
      isElectron: boolean
    }
  }
}
