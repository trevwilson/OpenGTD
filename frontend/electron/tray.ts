import { Tray, Menu, nativeImage, app } from 'electron'
import { join } from 'node:path'

let tray: Tray | null = null
let currentBadgeCount = 0

interface TrayCallbacks {
  onOpenApp: () => void
  onQuickCapture: () => void
  onQuit: () => void
}

export function createTray(callbacks: TrayCallbacks): void {
  const iconPath = join(__dirname, '../../resources/tray-icon.png')
  const icon = nativeImage.createFromPath(iconPath)

  tray = new Tray(icon.resize({ width: 16, height: 16 }))

  updateTrayMenu(callbacks)

  tray.setToolTip('GTD App')

  tray.on('click', () => {
    callbacks.onOpenApp()
  })
}

function updateTrayMenu(callbacks: TrayCallbacks): void {
  if (!tray) return

  const contextMenu = Menu.buildFromTemplate([
    {
      label: 'Open GTD App',
      click: callbacks.onOpenApp,
    },
    {
      label: 'Quick Capture',
      accelerator: 'CmdOrCtrl+Shift+Space',
      click: callbacks.onQuickCapture,
    },
    { type: 'separator' },
    {
      label: currentBadgeCount > 0
        ? `Inbox: ${currentBadgeCount} items`
        : 'Inbox empty',
      enabled: false,
    },
    { type: 'separator' },
    {
      label: 'Quit',
      click: callbacks.onQuit,
    },
  ])

  tray.setContextMenu(contextMenu)
}

export function updateTrayBadge(count: number): void {
  currentBadgeCount = count

  if (tray) {
    const title = count > 0 ? `(${count})` : ''
    tray.setTitle(title)
    tray.setToolTip(count > 0 ? `GTD App - ${count} items in inbox` : 'GTD App')
  }
}

export function destroyTray(): void {
  if (tray) {
    tray.destroy()
    tray = null
  }
}
