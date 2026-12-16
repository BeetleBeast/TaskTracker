// Tests run in English whatever the language of the machine running them (vite.config.ts).

/** Makes the device claim a language; the app reads it as it loads. */
export function speak(tag: string): void {
  Object.defineProperty(globalThis.navigator, 'language', { value: tag, configurable: true })
}

speak('en-GB')
