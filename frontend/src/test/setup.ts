import { vi } from 'vitest'
import '@testing-library/jest-dom'

// Mock PowerSync for tests since it requires WASM
vi.mock('@powersync/react', () => ({
  usePowerSync: vi.fn(() => ({
    execute: vi.fn(),
    getAll: vi.fn(),
  })),
  usePowerSyncQuery: vi.fn(() => ({
    data: [],
    isLoading: false,
    error: null,
  })),
  usePowerSyncWatchedQuery: vi.fn(() => ({
    data: [],
    isLoading: false,
    error: null,
  })),
  PowerSyncContext: {
    Provider: ({ children }: { children: React.ReactNode }) => children,
  },
}))

// Mock window.matchMedia for components using media queries
Object.defineProperty(window, 'matchMedia', {
  writable: true,
  value: vi.fn().mockImplementation((query: string) => ({
    matches: false,
    media: query,
    onchange: null,
    addListener: vi.fn(),
    removeListener: vi.fn(),
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
    dispatchEvent: vi.fn(),
  })),
})
