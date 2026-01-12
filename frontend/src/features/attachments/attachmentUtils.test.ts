import { describe, it, expect } from 'vitest'
import { formatFileSize } from './attachmentUtils'

describe('formatFileSize', () => {
  describe('bytes', () => {
    it('formats 0 bytes', () => {
      expect(formatFileSize(0)).toBe('0 B')
    })

    it('formats 1 byte', () => {
      expect(formatFileSize(1)).toBe('1.0 B')
    })

    it('formats 500 bytes', () => {
      expect(formatFileSize(500)).toBe('500.0 B')
    })

    it('formats 1023 bytes (just under 1 KB)', () => {
      expect(formatFileSize(1023)).toBe('1023.0 B')
    })
  })

  describe('kilobytes', () => {
    it('formats exactly 1 KB', () => {
      expect(formatFileSize(1024)).toBe('1.0 KB')
    })

    it('formats 1.5 KB', () => {
      expect(formatFileSize(1536)).toBe('1.5 KB')
    })

    it('formats 10 KB', () => {
      expect(formatFileSize(10240)).toBe('10.0 KB')
    })

    it('formats 999 KB', () => {
      expect(formatFileSize(1023 * 1024)).toBe('1023.0 KB')
    })
  })

  describe('megabytes', () => {
    it('formats exactly 1 MB', () => {
      expect(formatFileSize(1048576)).toBe('1.0 MB')
    })

    it('formats 1.5 MB', () => {
      expect(formatFileSize(1572864)).toBe('1.5 MB')
    })

    it('formats 100 MB', () => {
      expect(formatFileSize(104857600)).toBe('100.0 MB')
    })

    it('formats 512 MB (typical file limit)', () => {
      expect(formatFileSize(536870912)).toBe('512.0 MB')
    })
  })

  describe('gigabytes', () => {
    it('formats exactly 1 GB', () => {
      expect(formatFileSize(1073741824)).toBe('1.0 GB')
    })

    it('formats 2.5 GB', () => {
      expect(formatFileSize(2684354560)).toBe('2.5 GB')
    })
  })

  describe('edge cases', () => {
    it('rounds to 1 decimal place', () => {
      // 1.234 KB should show as 1.2 KB
      expect(formatFileSize(1264)).toBe('1.2 KB')
    })

    it('handles very small non-zero bytes', () => {
      expect(formatFileSize(1)).toBe('1.0 B')
    })

    it('handles boundary between KB and MB', () => {
      // Just under 1 MB
      expect(formatFileSize(1048575)).toBe('1024.0 KB')
      // Exactly 1 MB
      expect(formatFileSize(1048576)).toBe('1.0 MB')
    })
  })
})
