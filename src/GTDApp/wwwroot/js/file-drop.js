/**
 * Simple file drop handler for ProcessPage.
 * Reads dropped files and returns them as base64 for Blazor processing.
 */
window.GTD = window.GTD || {};

GTD.fileDrop = {
    MAX_INLINE_SIZE: 5 * 1024 * 1024, // 5MB - larger files skip base64
    MAX_FILE_SIZE: 512 * 1024 * 1024, // 512MB absolute limit
    _dotNetRef: null,

    /**
     * Register a Blazor component to receive file drop notifications.
     */
    register: function (dotNetRef) {
        this._dotNetRef = dotNetRef;
    },

    /**
     * Unregister the Blazor component.
     */
    unregister: function () {
        this._dotNetRef = null;
    },

    /**
     * Handle the drop event - reads files and notifies Blazor.
     * Call this from ondrop via inline JS.
     */
    handleDrop: async function (event) {
        event.preventDefault();
        event.stopPropagation(); // Prevent InboxDropZone from also handling this

        if (!event.dataTransfer || event.dataTransfer.files.length === 0) {
            return;
        }

        const files = Array.from(event.dataTransfer.files);
        const results = [];

        for (const file of files) {
            const fileData = await this.readFile(file);
            results.push(fileData);
        }

        // Notify Blazor
        if (this._dotNetRef && results.length > 0) {
            await this._dotNetRef.invokeMethodAsync('HandleDroppedFiles', results);
        }
    },

    readFile: function (file) {
        return new Promise((resolve) => {
            // Check absolute limit
            if (file.size > this.MAX_FILE_SIZE) {
                resolve({
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: '',
                    error: 'File exceeds 512MB limit'
                });
                return;
            }

            // Skip base64 for large files
            if (file.size > this.MAX_INLINE_SIZE) {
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
                const result = reader.result;
                resolve({
                    fileName: file.name,
                    mimeType: file.type || 'application/octet-stream',
                    size: file.size,
                    contentBase64: result.split(',')[1] || ''
                });
            };
            reader.onerror = () => {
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
};
