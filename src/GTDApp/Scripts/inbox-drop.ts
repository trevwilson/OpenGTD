/**
 * Inbox drop handler for drag-and-drop capture.
 * Captures drop data during the event for retrieval by Blazor.
 */

import { DropDataDto, DroppedFileDto, DropSourceType } from './types.js';

// Extend Window interface for GTD namespace
declare global {
    interface Window {
        GTD: {
            inboxDrop: InboxDropHandler;
        };
    }
}

interface InboxDropHandler {
    captureDropData(event: DragEvent): void;
    getDropData(): Promise<DropDataDto | null>;
}

const MAX_INLINE_SIZE = 5 * 1024 * 1024; // 5MB - files larger skip base64 transfer
const MAX_FILE_SIZE = 512 * 1024 * 1024; // 512MB - absolute limit

class InboxDrop implements InboxDropHandler {
    private lastDropData: DropDataDto | null = null;
    private filesReadingPromise: Promise<DroppedFileDto[]> | null = null;

    /**
     * Called during drop event to capture data before it's cleared.
     * Must be called synchronously during the event.
     */
    captureDropData(event: DragEvent): void {
        console.log('[InboxDrop] Capturing drop data');

        const dt = event.dataTransfer;
        if (!dt) {
            console.log('[InboxDrop] No dataTransfer');
            this.lastDropData = null;
            return;
        }

        console.log('[InboxDrop] Types:', Array.from(dt.types));
        console.log('[InboxDrop] Files:', dt.files?.length);

        // Capture text data synchronously (must happen during event)
        const data: DropDataDto = {
            files: [],
            plainText: dt.getData('text/plain') || null,
            htmlContent: dt.getData('text/html') || null,
            urls: [],
            detectedSource: DropSourceType.Unknown
        };

        // Extract URLs from uri-list or plain text
        const uriList = dt.getData('text/uri-list');
        if (uriList) {
            data.urls = uriList.split('\n').filter(u => u && !u.startsWith('#'));
        } else if (data.plainText) {
            const urlMatch = data.plainText.match(/https?:\/\/[^\s]+/gi);
            if (urlMatch) {
                data.urls = urlMatch;
            }
        }

        // Detect source type
        data.detectedSource = this.detectSourceType(dt, data);

        // Store partial data immediately
        this.lastDropData = data;

        // Read files asynchronously (File objects persist after event)
        if (dt.files && dt.files.length > 0) {
            const filePromises = Array.from(dt.files).map(file => this.readFile(file));
            this.filesReadingPromise = Promise.all(filePromises).then(files => {
                data.files = files;
                this.lastDropData = data;
                console.log('[InboxDrop] Files read:', files.length);
                this.filesReadingPromise = null;
                return files;
            });
        } else {
            this.filesReadingPromise = null;
        }

        console.log('[InboxDrop] Captured source:', DropSourceType[data.detectedSource]);
    }

    /**
     * Called by Blazor to retrieve the captured data.
     */
    async getDropData(): Promise<DropDataDto | null> {
        console.log('[InboxDrop] getDropData called, current data:', this.lastDropData);

        // Wait for file reading to complete if in progress
        if (this.filesReadingPromise) {
            console.log('[InboxDrop] Waiting for files to finish reading...');
            await this.filesReadingPromise;
            console.log('[InboxDrop] Files finished reading');
        }

        const data = this.lastDropData;
        this.lastDropData = null;

        console.log('[InboxDrop] Returning data:', data);
        return data;
    }

    private detectSourceType(dt: DataTransfer, data: DropDataDto): DropSourceType {
        if (dt.files && dt.files.length > 0) {
            return DropSourceType.LocalFiles;
        }

        if (data.urls.length > 0) {
            const url = data.urls[0].toLowerCase();
            if (url.includes('mail.google.com')) {
                return DropSourceType.GmailUrl;
            }
            if (url.includes('outlook.')) {
                return DropSourceType.OutlookUrl;
            }
            return DropSourceType.WebUrl;
        }

        if (data.plainText) {
            return DropSourceType.PlainText;
        }

        return DropSourceType.Unknown;
    }

    private readFile(file: File): Promise<DroppedFileDto> {
        return new Promise((resolve) => {
            // Reject files exceeding absolute limit
            if (file.size > MAX_FILE_SIZE) {
                console.log('[InboxDrop] File exceeds 512MB limit:', file.name, file.size);
                resolve({
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: '',
                    error: 'File exceeds 512MB limit'
                });
                return;
            }

            // Skip reading content for large files to avoid SignalR message size limits
            if (file.size > MAX_INLINE_SIZE) {
                console.log('[InboxDrop] File too large for inline transfer:', file.name, file.size);
                resolve({
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: '' // Empty - file reference only
                });
                return;
            }

            const reader = new FileReader();
            reader.onload = () => {
                const result = reader.result as string;
                resolve({
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: result.split(',')[1] || ''
                });
            };
            reader.onerror = () => {
                console.log('[InboxDrop] Error reading file:', file.name);
                resolve({
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: ''
                });
            };
            reader.readAsDataURL(file);
        });
    }
}

// Initialize global namespace and handler
window.GTD = window.GTD || {} as Window['GTD'];
window.GTD.inboxDrop = new InboxDrop();

// Set up global event listeners
function initializeEventListeners(): void {
    console.log('[InboxDrop] Setting up event listeners');

    let dragCounter = 0;

    // Track when drag enters/leaves the document to toggle fullpage drop zone
    document.addEventListener('dragenter', (e: DragEvent) => {
        dragCounter++;
        if (dragCounter === 1) {
            document.body.classList.add('is-dragging');
        }
        e.preventDefault();
    }, true);

    document.addEventListener('dragleave', () => {
        dragCounter--;
        if (dragCounter === 0) {
            document.body.classList.remove('is-dragging');
        }
    }, true);

    document.addEventListener('dragover', (e: DragEvent) => {
        e.preventDefault();
    }, true);

    // Capture phase listener to grab data before it's cleared
    document.addEventListener('drop', (e: DragEvent) => {
        // Reset drag state
        dragCounter = 0;
        document.body.classList.remove('is-dragging');

        const target = e.target as Element;
        const dropZone = target.closest('.inbox-drop-zone');
        if (dropZone) {
            console.log('[InboxDrop] Drop on inbox zone');
            e.preventDefault();
            window.GTD.inboxDrop.captureDropData(e);
        } else {
            // Prevent browser default even outside drop zones
            e.preventDefault();
        }
    }, true);
}

// Initialize on DOM ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initializeEventListeners);
} else {
    initializeEventListeners();
}

console.log('[InboxDrop] Script loaded');
