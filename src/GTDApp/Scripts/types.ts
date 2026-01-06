/**
 * Shared TypeScript types that mirror C# DTOs.
 * Keep in sync with GTDApp.Shared.DragDrop namespace.
 */

/**
 * DotNet JS Interop types provided by Blazor at runtime.
 */
export namespace DotNet {
    export interface DotNetObject {
        invokeMethodAsync<T>(methodName: string, ...args: unknown[]): Promise<T>;
        dispose(): void;
    }
}

/**
 * Unified GTD namespace interface for window.GTD.
 * All handlers extend this interface.
 */
export interface GTDNamespace {
    [key: string]: unknown;
}

declare global {
    interface Window {
        GTD: GTDNamespace;
    }
}

/**
 * Detected source type of dropped/pasted content.
 * Must match C# DropSourceType enum values.
 */
export enum DropSourceType {
    Unknown = 0,
    LocalFiles = 1,
    GmailUrl = 2,
    OutlookUrl = 3,
    WebUrl = 4,
    PlainText = 5,
    RichText = 6
}

/**
 * A file included in a drop/paste operation.
 * Mirrors C# DroppedFileDto.
 */
export interface DroppedFileDto {
    fileName: string;
    mimeType: string;
    size: number;
    contentBase64: string;
    /** Set when file exceeds absolute size limit */
    error?: string;
}

/**
 * Data received from a drop or paste operation.
 * Mirrors C# DropDataDto.
 */
export interface DropDataDto {
    files: DroppedFileDto[];
    plainText: string | null;
    htmlContent: string | null;
    urls: string[];
    detectedSource: DropSourceType;
}
