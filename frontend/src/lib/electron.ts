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

/**
 * Auth result type from OAuth flow.
 */
export interface ElectronAuthResult {
  success: boolean
  token?: string
  userId?: string | null
  error?: string
}

/**
 * Start the OAuth flow in the system browser.
 * Only works in Electron. Returns undefined if auth API unavailable.
 */
export async function startElectronOAuth(): Promise<ElectronAuthResult | undefined> {
  return window.electronAPI?.auth?.startOAuth()
}

/**
 * Get the stored auth token.
 * Only works in Electron. Returns undefined if auth API unavailable.
 */
export async function getElectronToken(): Promise<string | null | undefined> {
  return window.electronAPI?.auth?.getToken()
}

/**
 * Get the stored user ID.
 * Only works in Electron. Returns undefined if auth API unavailable.
 */
export async function getElectronUserId(): Promise<string | null | undefined> {
  return window.electronAPI?.auth?.getUserId()
}

/**
 * Check if authenticated in Electron.
 * Returns false if auth API unavailable.
 */
export async function isElectronAuthenticated(): Promise<boolean> {
  return (await window.electronAPI?.auth?.isAuthenticated()) ?? false
}

/**
 * Sign out in Electron.
 * No-op if auth API unavailable.
 */
export async function electronSignOut(): Promise<void> {
  await window.electronAPI?.auth?.signOut()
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
      auth: {
        startOAuth: () => Promise<ElectronAuthResult>
        getToken: () => Promise<string | null>
        getUserId: () => Promise<string | null>
        isAuthenticated: () => Promise<boolean>
        signOut: () => Promise<{ success: boolean }>
      }
    }
  }
}
