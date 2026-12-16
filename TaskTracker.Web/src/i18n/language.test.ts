import { afterEach, describe, expect, it, vi } from 'vitest'
import { deviceLanguage } from './language'
import { speak } from './test-setup'

function memory(first?: string): Storage {
  const items = new Map<string, string>(first === undefined ? [] : [['tasktracker.language', first]])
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

/** The module as a fresh start of the app would load it. */
async function started(tag: string, storage: Storage) {
  speak(tag)
  vi.stubGlobal('localStorage', storage)
  vi.resetModules()
  return await import('./language')
}

afterEach(() => {
  speak('en-GB')
  vi.unstubAllGlobals()
  vi.resetModules()
})

describe('deviceLanguage', () => {
  it.each([
    ['nl-BE', 'nl'],
    ['NL', 'nl'],
    ['fr-CA', 'fr'],
    ['en-US', 'en'],
    ['de-DE', 'en'],
    ['', 'en'],
    [undefined, 'en'],
  ])('%s gives %s', (tag, language) => expect(deviceLanguage(tag)).toBe(language))
})

describe('the language of this start', () => {
  it('is the stored choice', async () => {
    expect((await started('en-GB', memory('fr'))).language).toBe('fr')
  })

  it("is the device's when the stored value is junk", async () => {
    expect((await started('fr-FR', memory('xx'))).language).toBe('fr')
  })

  it("is the device's when storage throws", async () => {
    const blocked = memory()
    blocked.getItem = () => {
      throw new Error('SecurityError')
    }
    expect((await started('nl-NL', blocked)).language).toBe('nl')
  })
})

describe('chooseLanguage', () => {
  it('stores the choice and reloads', async () => {
    const storage = memory()
    const { chooseLanguage } = await started('en-GB', storage)
    const reload = vi.fn()
    chooseLanguage('nl', reload)
    expect(storage.getItem('tasktracker.language')).toBe('nl')
    expect(reload).toHaveBeenCalledOnce()
  })

  it('does not reload for the language already shown', async () => {
    const { chooseLanguage } = await started('en-GB', memory())
    const reload = vi.fn()
    chooseLanguage('en', reload)
    expect(reload).not.toHaveBeenCalled()
  })
})
