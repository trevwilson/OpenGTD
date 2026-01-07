import { app, BrowserWindow, shell, ipcMain, nativeImage } from 'electron'
import { join } from 'node:path'
import { electronApp, optimizer, is } from '@electron-toolkit/utils'
import { createTray, updateTrayBadge } from './tray'
import { registerGlobalShortcuts, unregisterGlobalShortcuts } from './shortcuts'
import { loadWindowState, saveWindowState } from './window'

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
      preload: join(__dirname, '../preload/index.js'),
      sandbox: false,
      contextIsolation: true,
      nodeIntegration: false,
    },
    title: 'GTD App',
    icon: join(__dirname, '../../resources/icon.png'),
  })

  mainWindow.on('ready-to-show', () => {
    mainWindow?.show()
  })

  mainWindow.on('close', (event) => {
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
    mainWindow.loadFile(join(__dirname, '../renderer/index.html'))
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
      preload: join(__dirname, '../preload/index.js'),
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
    quickCaptureWindow.loadFile(join(__dirname, '../renderer/index.html'), {
      hash: '/quick-capture',
    })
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
    electronApp.setAppUserModelId('com.gtdapp')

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
