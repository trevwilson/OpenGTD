/**
 * Shared TypeScript types that mirror C# DTOs.
 * Keep in sync with GTDApp.Shared.DragDrop namespace.
 */
/**
 * Detected source type of dropped/pasted content.
 * Must match C# DropSourceType enum values.
 */
export var DropSourceType;
(function (DropSourceType) {
    DropSourceType[DropSourceType["Unknown"] = 0] = "Unknown";
    DropSourceType[DropSourceType["LocalFiles"] = 1] = "LocalFiles";
    DropSourceType[DropSourceType["GmailUrl"] = 2] = "GmailUrl";
    DropSourceType[DropSourceType["OutlookUrl"] = 3] = "OutlookUrl";
    DropSourceType[DropSourceType["WebUrl"] = 4] = "WebUrl";
    DropSourceType[DropSourceType["PlainText"] = 5] = "PlainText";
    DropSourceType[DropSourceType["RichText"] = 6] = "RichText";
})(DropSourceType || (DropSourceType = {}));
//# sourceMappingURL=types.js.map