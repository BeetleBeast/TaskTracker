// For tests: a module as it would load on a device set to another language.

import { vi } from 'vitest'
import { LOCALES, type Language } from './language'
import { speak } from './test-setup'

export async function loadIn<T>(language: Language, load: () => Promise<T>): Promise<T> {
  speak(LOCALES[language])
  vi.resetModules()
  try {
    return await load()
  } finally {
    speak('en-GB')
    vi.resetModules()
  }
}
