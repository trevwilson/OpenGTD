import { BrowserWindow, screen } from 'electron'
import { readFileSync, writeFileSync, existsSync, mkdirSync } from 'node:fs'
import { join } from 'node:path'
import { app } from 'electron'

interface WindowState {
  width: number
  height: number
  x?: number
  y?: number
  isMaximized?: boolean
}

const DEFAULT_STATE: WindowState = {
  width: 1200,
  height: 800,
}

function getConfigPath(): string {
  const userDataPath = app.getPath('userData')
  return join(userDataPath, 'window-state.json')
}

export function loadWindowState(): WindowState {
  try {
    const configPath = getConfigPath()
    if (existsSync(configPath)) {
      const data = readFileSync(configPath, 'utf-8')
      const state = JSON.parse(data) as WindowState

      // Validate that the window is within screen bounds
      const displays = screen.getAllDisplays()
      const inBounds = displays.some((display) => {
        const { x, y, width, height } = display.bounds
        return (
          state.x !== undefined &&
          state.y !== undefined &&
          state.x >= x &&
          state.x < x + width &&
          state.y >= y &&
          state.y < y + height
        )
      })

      if (inBounds) {
        return state
      }
    }
  } catch (error) {
    console.warn('Failed to load window state:', error)
  }

  return { ...DEFAULT_STATE }
}

export function saveWindowState(window: BrowserWindow): void {
  try {
    const bounds = window.getBounds()
    const isMaximized = window.isMaximized()

    const state: WindowState = {
      width: bounds.width,
      height: bounds.height,
      x: bounds.x,
      y: bounds.y,
      isMaximized,
    }

    const configPath = getConfigPath()
    const configDir = join(configPath, '..')

    if (!existsSync(configDir)) {
      mkdirSync(configDir, { recursive: true })
    }

    writeFileSync(configPath, JSON.stringify(state, null, 2))
  } catch (error) {
    console.warn('Failed to save window state:', error)
  }
}
