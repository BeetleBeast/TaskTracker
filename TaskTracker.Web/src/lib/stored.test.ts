import { describe, expect, it } from 'vitest'
import { readStored, writeStored } from './stored'

function memory(): Storage {
  const items = new Map<string, string>()
  return {
    getItem: (k) => items.get(k) ?? null,
    setItem: (k, v) => void items.set(k, v),
    removeItem: (k) => void items.delete(k),
    clear: () => items.clear(),
    key: () => null,
    get length() {
      return items.size
    },
  }
}

const blocked = (): Storage => {
  throw new Error('SecurityError')
}

describe('stored preferences', () => {
  it('gives back what was written', () => {
    const storage = memory()
    writeStored('theme', 'dark', () => storage)
    expect(readStored('theme', ['system', 'light', 'dark'], 'system', () => storage)).toBe('dark')
  })

  it('falls back when nothing or an unknown value is stored', () => {
    const storage = memory()
    expect(readStored('theme', ['system', 'dark'], 'system', () => storage)).toBe('system')
    storage.setItem('tasktracker.theme', 'purple')
    expect(readStored('theme', ['system', 'dark'], 'system', () => storage)).toBe('system')
  })

  it('works with the default when the browser blocks storage', () => {
    expect(() => writeStored('theme', 'dark', blocked)).not.toThrow()
    expect(readStored('theme', ['system', 'dark'], 'system', blocked)).toBe('system')
  })
})
