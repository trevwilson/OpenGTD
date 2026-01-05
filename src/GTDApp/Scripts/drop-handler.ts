/**
 * Unified drop handler for drag-and-drop functionality.
 * Supports multiple drop zones with different behaviors.
 *
 * Usage:
 * 1. Register a drop zone: GTD.dropHandler.register('my-zone', dotNetRef, { filesOnly: true })
 * 2. Add to element: ondrop="GTD.dropHandler.handleDrop(event, 'my-zone')"
 * 3. Implement [JSInvokable] HandleDroppedFiles or HandleDropData in Blazor
 */

import { DropDataDto, DroppedFileDto, DropSourceType } from './types.js';

/**
 * DotNet JS Interop types provided by Blazor at runtime.
 */
declare namespace DotNet {
    interface DotNetObject {
        invokeMethodAsync<T>(methodName: string, ...args: unknown[]): Promise<T>;
        dispose(): void;
    }
}

declare global {
    interface Window {
        GTD: {
            dropHandler: DropHandler;
            // Keep inboxDrop reference for backwards compatibility during migration
            inboxDrop?: unknown;
        };
    }
}

interface DropZoneOptions {
    /** Method name to invoke on the DotNetObjectReference */
    callbackMethod?: string;
    /** If true, only extract files (for attachments). If false, extract full drop data (files, URLs, text) */
    filesOnly?: boolean;
}

interface DropZoneHandler {
    dotNetRef: DotNet.DotNetObject;
    callbackMethod: string;
    filesOnly: boolean;
}

interface DropHandler {
    register(elementId: string, dotNetRef: DotNet.DotNetObject, options?: DropZoneOptions): void;
    unregister(elementId: string): void;
    handleDrop(event: DragEvent, elementId: string): Promise<void>;
}

const MAX_INLINE_SIZE = 5 * 1024 * 1024; // 5MB - files larger skip base64 transfer
const MAX_FILE_SIZE = 512 * 1024 * 1024; // 512MB - absolute limit

class UnifiedDropHandler implements DropHandler {
    private handlers = new Map<string, DropZoneHandler>();

    /**
     * Register a drop zone element to receive drop callbacks.
     */
    register(elementId: string, dotNetRef: DotNet.DotNetObject, options: DropZoneOptions = {}): void {
        console.log('[DropHandler] Registering:', elementId, options);
        this.handlers.set(elementId, {
            dotNetRef,
            callbackMethod: options.callbackMethod || (options.filesOnly ? 'HandleDroppedFiles' : 'HandleDropData'),
            filesOnly: options.filesOnly ?? false
        });
    }

    /**
     * Unregister a drop zone.
     */
    unregister(elementId: string): void {
        console.log('[DropHandler] Unregistering:', elementId);
        this.handlers.delete(elementId);
    }

    /**
     * Handle a drop event. Call this from ondrop="GTD.dropHandler.handleDrop(event, 'elementId')"
     */
    async handleDrop(event: DragEvent, elementId: string): Promise<void> {
        event.preventDefault();
        event.stopPropagation();

        const handler = this.handlers.get(elementId);
        if (!handler) {
            console.warn('[DropHandler] No handler registered for:', elementId);
            return;
        }

        const dt = event.dataTransfer;
        if (!dt) {
            console.warn('[DropHandler] No dataTransfer on drop event');
            return;
        }

        console.log('[DropHandler] Processing drop for:', elementId, 'filesOnly:', handler.filesOnly);

        try {
            if (handler.filesOnly) {
                // Simple files-only mode for attachments
                const files = await this.readFiles(dt.files);
                if (files.length > 0) {
                    await handler.dotNetRef.invokeMethodAsync(handler.callbackMethod, files);
                }
            } else {
                // Full drop data mode for inbox (files, URLs, text)
                const dropData = await this.readDropData(dt);
                if (dropData.files.length > 0 || dropData.urls.length > 0 || dropData.plainText) {
                    await handler.dotNetRef.invokeMethodAsync(handler.callbackMethod, dropData);
                }
            }
        } catch (error) {
            console.error('[DropHandler] Error invoking callback:', error);
        }
    }

    /**
     * Read all files from a FileList.
     */
    private async readFiles(fileList: FileList | null): Promise<DroppedFileDto[]> {
        if (!fileList || fileList.length === 0) return [];

        const files = Array.from(fileList);
        const results: DroppedFileDto[] = [];

        for (const file of files) {
            const fileData = await this.readFile(file);
            results.push(fileData);
        }

        return results;
    }

    /**
     * Read full drop data including files, URLs, and text.
     */
    private async readDropData(dt: DataTransfer): Promise<DropDataDto> {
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

        // Read files asynchronously
        if (dt.files && dt.files.length > 0) {
            data.files = await this.readFiles(dt.files);
        }

        return data;
    }

    /**
     * Detect the source type of the drop.
     */
    private detectSourceType(dt: DataTransfer, data: DropDataDto): DropSourceType {
        // Check for local files
        if (dt.files && dt.files.length > 0) {
            return DropSourceType.LocalFiles;
        }

        // Check URLs for known patterns
        for (const url of data.urls) {
            if (url.includes('mail.google.com')) return DropSourceType.GmailUrl;
            if (url.includes('outlook.live.com') || url.includes('outlook.office.com')) return DropSourceType.OutlookUrl;
        }

        if (data.urls.length > 0) return DropSourceType.WebUrl;
        if (data.htmlContent) return DropSourceType.RichText;
        if (data.plainText) return DropSourceType.PlainText;

        return DropSourceType.Unknown;
    }

    /**
     * Read a single file and return its data.
     */
    private readFile(file: File): Promise<DroppedFileDto> {
        return new Promise((resolve) => {
            // Check absolute limit
            if (file.size > MAX_FILE_SIZE) {
                console.log('[DropHandler] File exceeds 512MB limit:', file.name);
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
                console.log('[DropHandler] File too large for inline transfer:', file.name);
                resolve({
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: ''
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
                console.log('[DropHandler] Error reading file:', file.name);
                resolve({
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: '',
                    error: 'Failed to read file'
                });
            };
            reader.readAsDataURL(file);
        });
    }
}

// Initialize global namespace and handler
window.GTD = window.GTD || {} as Window['GTD'];
window.GTD.dropHandler = new UnifiedDropHandler();

// Set up body class toggling for drag visual feedback
let dragCounter = 0;

document.addEventListener('dragenter', () => {
    dragCounter++;
    if (dragCounter === 1) {
        document.body.classList.add('is-dragging');
    }
}, true);

document.addEventListener('dragleave', () => {
    dragCounter--;
    if (dragCounter === 0) {
        document.body.classList.remove('is-dragging');
    }
}, true);

document.addEventListener('drop', () => {
    dragCounter = 0;
    document.body.classList.remove('is-dragging');
}, true);

document.addEventListener('dragover', (e) => {
    e.preventDefault(); // Required to allow drop
}, true);

console.log('[DropHandler] Unified drop handler loaded');
