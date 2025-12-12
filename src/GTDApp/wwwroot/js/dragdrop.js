// GTD App - Drag and Drop Interop Module
// Provides DataTransfer access for Blazor components

window.GTD = window.GTD || {};

window.GTD.dragdrop = {
    // Store reference to .NET object for callbacks
    _dotNetRef: null,
    _isInitialized: false,

    // Store the last captured drop data for retrieval
    _lastDropData: null,

    // Initialize global drop zone and paste handling
    initialize: function (dotNetRef) {
        console.log('[GTD DragDrop] Initializing...');

        if (this._isInitialized) {
            // Update reference if re-initializing
            console.log('[GTD DragDrop] Already initialized, updating dotNetRef');
            this._dotNetRef = dotNetRef;
            return;
        }

        this._dotNetRef = dotNetRef;
        this._isInitialized = true;

        // Global paste handler
        document.addEventListener('paste', this._handlePaste.bind(this));

        // Capture drop data synchronously before Blazor's event handler
        document.addEventListener('drop', this._captureDropData.bind(this), true);

        // CRITICAL: Prevent default drag/drop behavior on document to stop Chrome's default handling
        document.addEventListener('dragover', (e) => {
            e.preventDefault();
            e.stopPropagation();
        }, true);

        document.addEventListener('drop', (e) => {
            // Always prevent Chrome's default file handling
            e.preventDefault();
            e.stopPropagation();
        }, true);

        document.addEventListener('dragenter', (e) => {
            e.preventDefault();
        }, true);

        console.log('[GTD DragDrop] Initialized successfully');
    },

    // Capture drop data synchronously during the drop event (before it's cleared)
    _captureDropData: async function (e) {
        console.log('[GTD DragDrop] Drop event captured', e.target);

        // Only capture if we're on the drop zone
        const dropZone = e.target.closest('.global-drop-zone');
        if (!dropZone) {
            console.log('[GTD DragDrop] Not in drop zone, ignoring');
            return;
        }

        console.log('[GTD DragDrop] Processing drop in zone');

        const dataTransfer = e.dataTransfer;
        if (!dataTransfer) {
            console.log('[GTD DragDrop] No dataTransfer');
            this._lastDropData = null;
            return;
        }

        console.log('[GTD DragDrop] DataTransfer types:', dataTransfer.types);
        console.log('[GTD DragDrop] Files count:', dataTransfer.files?.length);

        // Capture data synchronously
        const result = {
            files: [],
            plainText: null,
            htmlContent: null,
            urls: [],
            detectedSource: 'Unknown'
        };

        // Extract text data synchronously
        if (dataTransfer.types.includes('text/plain')) {
            result.plainText = dataTransfer.getData('text/plain');
        }

        if (dataTransfer.types.includes('text/html')) {
            result.htmlContent = dataTransfer.getData('text/html');
        }

        if (dataTransfer.types.includes('text/uri-list')) {
            const uriList = dataTransfer.getData('text/uri-list');
            result.urls = uriList.split('\n').filter(u => u && !u.startsWith('#'));
        }

        // Extract URLs from plain text if not in uri-list
        if (result.urls.length === 0 && result.plainText) {
            result.urls = this._extractUrls(result.plainText);
        }

        // Read files asynchronously (the files array persists)
        if (dataTransfer.files && dataTransfer.files.length > 0) {
            const filePromises = [];
            for (let i = 0; i < dataTransfer.files.length; i++) {
                const file = dataTransfer.files[i];
                filePromises.push(this._readFileAsBase64(file).then(fileData => ({
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: fileData
                })));
            }
            result.files = await Promise.all(filePromises);
        }

        // Detect source type
        result.detectedSource = this._detectSource(result);

        // Store for retrieval by Blazor
        this._lastDropData = result;

        console.log('[GTD DragDrop] Processed result:', result);

        // Directly invoke Blazor if we have data
        if (this._dotNetRef && (result.files.length > 0 || result.urls.length > 0 ||
            (result.plainText && result.plainText.trim().length > 0))) {
            console.log('[GTD DragDrop] Invoking Blazor HandleDrop');
            try {
                await this._dotNetRef.invokeMethodAsync('HandleDrop', result);
                console.log('[GTD DragDrop] Blazor HandleDrop completed');
            } catch (err) {
                console.error('[GTD DragDrop] Error invoking Blazor:', err);
            }
        } else {
            console.log('[GTD DragDrop] No meaningful data to send, dotNetRef:', !!this._dotNetRef);
        }
    },

    // Extract data from a drop event
    // Called from Blazor via JS interop
    getDropData: async function (dataTransfer) {
        const result = {
            files: [],
            plainText: null,
            htmlContent: null,
            urls: [],
            detectedSource: 'Unknown'
        };

        if (!dataTransfer) {
            return result;
        }

        // Extract text data
        if (dataTransfer.types.includes('text/plain')) {
            result.plainText = dataTransfer.getData('text/plain');
        }

        if (dataTransfer.types.includes('text/html')) {
            result.htmlContent = dataTransfer.getData('text/html');
        }

        if (dataTransfer.types.includes('text/uri-list')) {
            const uriList = dataTransfer.getData('text/uri-list');
            result.urls = uriList.split('\n').filter(u => u && !u.startsWith('#'));
        }

        // Extract URLs from plain text if not in uri-list
        if (result.urls.length === 0 && result.plainText) {
            const extractedUrls = this._extractUrls(result.plainText);
            result.urls = extractedUrls;
        }

        // Extract files
        if (dataTransfer.files && dataTransfer.files.length > 0) {
            for (let i = 0; i < dataTransfer.files.length; i++) {
                const file = dataTransfer.files[i];
                const fileData = await this._readFileAsBase64(file);
                result.files.push({
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: fileData
                });
            }
        }

        // Detect source type
        result.detectedSource = this._detectSource(result);

        return result;
    },

    // Handle paste events
    _handlePaste: async function (e) {
        // Don't intercept if user is in an editable element
        const activeEl = document.activeElement;
        if (activeEl) {
            const tagName = activeEl.tagName.toLowerCase();
            if (tagName === 'input' || tagName === 'textarea' || activeEl.isContentEditable) {
                return;
            }
        }

        if (!this._dotNetRef) {
            return;
        }

        const clipboardData = e.clipboardData;
        if (!clipboardData) {
            return;
        }

        const result = {
            files: [],
            plainText: null,
            htmlContent: null,
            urls: [],
            detectedSource: 'Unknown'
        };

        // Extract text
        result.plainText = clipboardData.getData('text/plain');
        result.htmlContent = clipboardData.getData('text/html');

        // Extract URLs from text
        if (result.plainText) {
            result.urls = this._extractUrls(result.plainText);
        }

        // Extract files (e.g., pasted images)
        if (clipboardData.files && clipboardData.files.length > 0) {
            for (let i = 0; i < clipboardData.files.length; i++) {
                const file = clipboardData.files[i];
                const fileData = await this._readFileAsBase64(file);
                result.files.push({
                    fileName: file.name || this._generateFileName(file.type),
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: fileData
                });
            }
        }

        // Detect source
        result.detectedSource = this._detectSource(result);

        // Only notify Blazor if we have something meaningful
        if (result.files.length > 0 || result.urls.length > 0 ||
            (result.plainText && result.plainText.trim().length > 0)) {
            e.preventDefault();
            await this._dotNetRef.invokeMethodAsync('HandlePaste', result);
        }
    },

    // Read file as base64 string
    _readFileAsBase64: function (file) {
        return new Promise((resolve, reject) => {
            const reader = new FileReader();
            reader.onload = () => {
                // Remove the data URL prefix to get just the base64 content
                const base64 = reader.result.split(',')[1];
                resolve(base64);
            };
            reader.onerror = reject;
            reader.readAsDataURL(file);
        });
    },

    // Extract URLs from text
    _extractUrls: function (text) {
        if (!text) return [];

        // Match URLs - simplified regex that catches most URLs
        const urlRegex = /https?:\/\/[^\s<>"{}|\\^`\[\]]+/gi;
        const matches = text.match(urlRegex);
        return matches ? [...new Set(matches)] : []; // Deduplicate
    },

    // Detect the source type based on content
    _detectSource: function (data) {
        // Files take priority
        if (data.files && data.files.length > 0) {
            return 'LocalFiles';
        }

        // Check URLs
        if (data.urls && data.urls.length > 0) {
            const url = data.urls[0].toLowerCase();

            // Gmail detection
            if (url.includes('mail.google.com/mail')) {
                return 'GmailUrl';
            }

            // Outlook/Office 365
            if (url.includes('outlook.office.com') || url.includes('outlook.live.com')) {
                return 'OutlookUrl';
            }

            // Generic web URL
            return 'WebUrl';
        }

        // Rich text (has HTML but might just be formatted text)
        if (data.htmlContent && data.htmlContent.trim().length > 0) {
            return 'RichText';
        }

        // Plain text
        if (data.plainText && data.plainText.trim().length > 0) {
            return 'PlainText';
        }

        return 'Unknown';
    },

    // Generate a filename for pasted files (e.g., screenshots)
    _generateFileName: function (mimeType) {
        const extension = this._getExtensionFromMime(mimeType);
        const timestamp = new Date().toISOString().replace(/[:.]/g, '-').substring(0, 19);
        return `pasted-${timestamp}${extension}`;
    },

    // Get file extension from MIME type
    _getExtensionFromMime: function (mimeType) {
        const mimeMap = {
            'image/png': '.png',
            'image/jpeg': '.jpg',
            'image/gif': '.gif',
            'image/webp': '.webp',
            'image/svg+xml': '.svg',
            'text/plain': '.txt',
            'text/html': '.html',
            'application/pdf': '.pdf',
            'application/json': '.json'
        };
        return mimeMap[mimeType] || '';
    },

    // Cleanup
    dispose: function () {
        this._dotNetRef = null;
        // Note: We don't remove event listeners as the page will be unloaded anyway
    }
};
