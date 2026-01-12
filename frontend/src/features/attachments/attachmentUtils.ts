/**
 * Format a byte count to a human-readable file size string.
 * Examples: 0 → "0 B", 1024 → "1.0 KB", 1536 → "1.5 KB", 1048576 → "1.0 MB"
 */
export function formatFileSize(bytes: number): string {
  const sizes = ['B', 'KB', 'MB', 'GB']
  if (bytes === 0) return '0 B'
  const i = Math.floor(Math.log(bytes) / Math.log(1024))
  return `${(bytes / Math.pow(1024, i)).toFixed(1)} ${sizes[i]}`
}
