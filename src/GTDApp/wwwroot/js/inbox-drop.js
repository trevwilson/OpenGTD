// Simple inbox drop handler
// Captures drop data during the event for retrieval by Blazor

window.GTD = window.GTD || {};

window.GTD.inboxDrop = {
    _lastDropData: null,
    _filesReadingPromise: null,

    // Called during drop event to capture data before it's cleared
    captureDropData: function(event) {
        console.log('[InboxDrop] Capturing drop data');

        const dt = event.dataTransfer;
        if (!dt) {
            console.log('[InboxDrop] No dataTransfer');
            this._lastDropData = null;
            return;
        }

        console.log('[InboxDrop] Types:', Array.from(dt.types));
        console.log('[InboxDrop] Files:', dt.files?.length);

        // Capture synchronously
        const data = {
            files: [],
            plainText: dt.getData('text/plain') || null,
            htmlContent: dt.getData('text/html') || null,
            urls: [],
            detectedSource: 0 // Unknown - use numeric to match C# enum
        };

        // Extract URLs
        const uriList = dt.getData('text/uri-list');
        if (uriList) {
            data.urls = uriList.split('\n').filter(u => u && !u.startsWith('#'));
        } else if (data.plainText) {
            const urlMatch = data.plainText.match(/https?:\/\/[^\s]+/gi);
            if (urlMatch) data.urls = urlMatch;
        }

        // We'll read files async and store
        const filePromises = [];
        if (dt.files && dt.files.length > 0) {
            for (let i = 0; i < dt.files.length; i++) {
                const file = dt.files[i];
                filePromises.push(this._readFile(file));
            }
        }

        // Detect source - use numeric values to match C# enum
        // 0=Unknown, 1=LocalFiles, 2=GmailUrl, 3=OutlookUrl, 4=WebUrl, 5=PlainText, 6=RichText
        if (dt.files && dt.files.length > 0) {
            data.detectedSource = 1; // LocalFiles
        } else if (data.urls.length > 0) {
            const url = data.urls[0].toLowerCase();
            if (url.includes('mail.google.com')) {
                data.detectedSource = 2; // GmailUrl
            } else if (url.includes('outlook.')) {
                data.detectedSource = 3; // OutlookUrl
            } else {
                data.detectedSource = 4; // WebUrl
            }
        } else if (data.plainText) {
            data.detectedSource = 5; // PlainText
        }

        // Store partial data immediately
        this._lastDropData = data;

        // Read files async (they persist after event)
        if (filePromises.length > 0) {
            this._filesReadingPromise = Promise.all(filePromises).then(files => {
                data.files = files;
                this._lastDropData = data;
                console.log('[InboxDrop] Files read:', files.length);
                this._filesReadingPromise = null;
            });
        } else {
            this._filesReadingPromise = null;
        }

        console.log('[InboxDrop] Captured:', data.detectedSource);
    },

    // Called by Blazor to retrieve the captured data
    getDropData: async function() {
        console.log('[InboxDrop] getDropData called, current data:', this._lastDropData);

        // Wait for file reading to complete if in progress
        if (this._filesReadingPromise) {
            console.log('[InboxDrop] Waiting for files to finish reading...');
            await this._filesReadingPromise;
            console.log('[InboxDrop] Files finished reading');
        }

        const data = this._lastDropData;
        this._lastDropData = null;

        console.log('[InboxDrop] Returning data:', data);
        return data;
    },

    _readFile: function(file) {
        return new Promise((resolve) => {
            // Skip reading content for large files (> 5MB) to avoid SignalR message size limits
            const MAX_FILE_SIZE = 5 * 1024 * 1024; // 5MB

            if (file.size > MAX_FILE_SIZE) {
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
                resolve({
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: reader.result.split(',')[1]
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
};

// Set up global capture on drop zones
document.addEventListener('DOMContentLoaded', () => {
    console.log('[InboxDrop] Setting up event listeners');

    let dragCounter = 0;

    // Track when drag enters/leaves the document to toggle fullpage drop zone
    document.addEventListener('dragenter', (e) => {
        dragCounter++;
        if (dragCounter === 1) {
            document.body.classList.add('is-dragging');
        }
        // Always prevent default to enable dropping
        e.preventDefault();
    }, true);

    document.addEventListener('dragleave', (e) => {
        dragCounter--;
        if (dragCounter === 0) {
            document.body.classList.remove('is-dragging');
        }
    }, true);

    document.addEventListener('dragover', (e) => {
        // Always prevent default to enable dropping
        e.preventDefault();
    }, true);

    // Capture phase listener to grab data before it's cleared
    // DO NOT stopPropagation - Blazor needs to receive the event too
    document.addEventListener('drop', (e) => {
        // Reset drag state
        dragCounter = 0;
        document.body.classList.remove('is-dragging');

        const dropZone = e.target.closest('.inbox-drop-zone');
        if (dropZone) {
            console.log('[InboxDrop] Drop on inbox zone');
            e.preventDefault(); // Prevent browser default, but let event bubble to Blazor
            window.GTD.inboxDrop.captureDropData(e);
        } else {
            // Prevent Chrome default even outside drop zones
            e.preventDefault();
        }
    }, true);
});

console.log('[InboxDrop] Script loaded');
