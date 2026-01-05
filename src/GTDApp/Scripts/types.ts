/**
 * Shared TypeScript types that mirror C# DTOs.
 * Keep in sync with GTDApp.Shared.DragDrop namespace.
 */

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
