import { app, BrowserWindow, shell, ipcMain, protocol, net } from 'electron'
import { join, resolve, relative, isAbsolute } from 'node:path'
import { pathToFileURL } from 'node:url'
import { electronApp, optimizer, is } from '@electron-toolkit/utils'
import { createTray, updateTrayBadge } from './tray'
import { registerGlobalShortcuts, unregisterGlobalShortcuts } from './shortcuts'
import { loadWindowState, saveWindowState } from './window'
import {
  startOAuthFlow,
  getStoredToken,
  getStoredUserId,
  clearStoredToken,
  isAuthenticated,
} from './auth'

// Custom protocol for Clerk compatibility
// Must be registered before app.ready
const PROTOCOL_SCHEME = 'opengtd'

protocol.registerSchemesAsPrivileged([
  {
    scheme: PROTOCOL_SCHEME,
    privileges: {
      standard: true,
      secure: true,
      supportFetchAPI: true,
      corsEnabled: true,
      stream: true,
    },
  },
])

let mainWindow: BrowserWindow | null = null
let quickCaptureWindow: BrowserWindow | null = null

function createMainWindow(): void {
  const windowState = loadWindowState()

  mainWindow = new BrowserWindow({
    width: windowState.width,
    height: windowState.height,
    x: windowState.x,
    y: windowState.y,
    show: false,
    autoHideMenuBar: true,
    ...(process.platform === 'linux' ? {} : {}),
    webPreferences: {
      preload: join(__dirname, '../preload/index.cjs'),
      sandbox: false,
      contextIsolation: true,
      nodeIntegration: false,
    },
    title: 'OpenGTD',
    icon: join(__dirname, '../../public/icons/icon.svg'),
  })

  mainWindow.on('ready-to-show', () => {
    mainWindow?.show()
    // Enable dev shortcuts in production (DevTools, Refresh)
    mainWindow?.webContents.on('before-input-event', (event, input) => {
      if (input.control && input.shift && input.key.toLowerCase() === 'i') {
        mainWindow?.webContents.toggleDevTools()
        event.preventDefault()
      }
      if (input.control && input.key.toLowerCase() === 'r') {
        mainWindow?.webContents.reload()
        event.preventDefault()
      }
    })
  })

  mainWindow.on('close', () => {
    if (mainWindow) {
      saveWindowState(mainWindow)
    }
  })

  mainWindow.webContents.setWindowOpenHandler((details) => {
    shell.openExternal(details.url)
    return { action: 'deny' }
  })

  // Load the app
  if (is.dev && process.env['ELECTRON_RENDERER_URL']) {
    mainWindow.loadURL(process.env['ELECTRON_RENDERER_URL'])
  } else {
    // Use custom protocol for Clerk compatibility
    mainWindow.loadURL(`${PROTOCOL_SCHEME}://localhost/`)
  }
}

function createQuickCaptureWindow(): void {
  if (quickCaptureWindow) {
    quickCaptureWindow.show()
    quickCaptureWindow.focus()
    return
  }

  quickCaptureWindow = new BrowserWindow({
    width: 500,
    height: 200,
    frame: false,
    transparent: true,
    alwaysOnTop: true,
    resizable: false,
    skipTaskbar: true,
    show: false,
    webPreferences: {
      preload: join(__dirname, '../preload/index.cjs'),
      sandbox: false,
      contextIsolation: true,
      nodeIntegration: false,
    },
  })

  quickCaptureWindow.on('closed', () => {
    quickCaptureWindow = null
  })

  quickCaptureWindow.on('blur', () => {
    quickCaptureWindow?.hide()
  })

  quickCaptureWindow.on('ready-to-show', () => {
    quickCaptureWindow?.show()
  })

  // Load quick capture page
  if (is.dev && process.env['ELECTRON_RENDERER_URL']) {
    quickCaptureWindow.loadURL(`${process.env['ELECTRON_RENDERER_URL']}#/quick-capture`)
  } else {
    // Use custom protocol for Clerk compatibility
    quickCaptureWindow.loadURL(`${PROTOCOL_SCHEME}://localhost/#/quick-capture`)
  }
}

// Prevent multiple instances
const gotTheLock = app.requestSingleInstanceLock()

if (!gotTheLock) {
  app.quit()
} else {
  app.on('second-instance', () => {
    if (mainWindow) {
      if (mainWindow.isMinimized()) mainWindow.restore()
      mainWindow.focus()
    }
  })

  app.whenReady().then(() => {
    // Set app user model id for Windows
    electronApp.setAppUserModelId('com.opengtd')

    // Register custom protocol handler for production builds
    // Maps opengtd://path to the renderer files
    if (!is.dev) {
      const rendererDir = join(__dirname, '../renderer')
      protocol.handle(PROTOCOL_SCHEME, (request) => {
        // Parse the URL and get the pathname
        const url = new URL(request.url)
        let pathname: string
        try {
          pathname = decodeURIComponent(url.pathname)
        } catch {
          return new Response('Bad Request', { status: 400 })
        }

        // Default to index.html for root
        if (pathname === '/' || pathname === '') {
          pathname = '/index.html'
        }

        const safePath = pathname.replace(/^\/+/, '')
        const filePath = resolve(rendererDir, safePath)
        const relativePath = relative(rendererDir, filePath)

        // Prevent path traversal outside of renderer directory
        if (relativePath.startsWith('..') || isAbsolute(relativePath)) {
          return new Response('Not found', { status: 404 })
        }

        const fileUrl = pathToFileURL(filePath).href
        return net.fetch(fileUrl)
      })
    }

    // Default open or close DevTools by F12 in development
    app.on('browser-window-created', (_, window) => {
      optimizer.watchWindowShortcuts(window)
    })

    // IPC handlers
    ipcMain.on('set-badge-count', (_event, count: number) => {
      updateTrayBadge(count)
      if (process.platform === 'darwin') {
        app.setBadgeCount(count)
      }
    })

    ipcMain.on('minimize-to-tray', () => {
      mainWindow?.hide()
    })

    ipcMain.on('close-quick-capture', () => {
      quickCaptureWindow?.hide()
    })

    ipcMain.handle('get-platform', () => process.platform)

    // Auth IPC handlers
    ipcMain.handle('auth:start-oauth', async () => {
      try {
        const result = await startOAuthFlow()
        // Reload the main window to pick up the new auth state
        mainWindow?.webContents.reload()
        return { success: true, ...result }
      } catch (error) {
        return { success: false, error: (error as Error).message }
      }
    })

    ipcMain.handle('auth:get-token', () => getStoredToken())
    ipcMain.handle('auth:get-user-id', () => getStoredUserId())
    ipcMain.handle('auth:is-authenticated', () => isAuthenticated())
    ipcMain.handle('auth:sign-out', () => {
      clearStoredToken()
      mainWindow?.webContents.reload()
      return { success: true }
    })

    // Create main window
    createMainWindow()

    // Create system tray
    createTray({
      onOpenApp: () => {
        mainWindow?.show()
        mainWindow?.focus()
      },
      onQuickCapture: () => createQuickCaptureWindow(),
      onQuit: () => {
        app.quit()
      },
    })

    // Register global shortcuts
    registerGlobalShortcuts({
      onQuickCapture: () => createQuickCaptureWindow(),
    })

    app.on('activate', () => {
      if (BrowserWindow.getAllWindows().length === 0) {
        createMainWindow()
      }
    })
  })

  app.on('window-all-closed', () => {
    if (process.platform !== 'darwin') {
      app.quit()
    }
  })

  app.on('will-quit', () => {
    unregisterGlobalShortcuts()
  })
}
