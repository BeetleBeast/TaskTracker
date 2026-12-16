// Which language the app speaks. It is settled once, as the app loads: many texts are built then, so a change
// of language reloads the app (chooseLanguage).

import { readStored, writeStored } from '../lib/stored'

export const LANGUAGES = ['en', 'nl', 'fr'] as const
export type Language = (typeof LANGUAGES)[number]

/** Each in its own language, so it can be found by someone who can't read the one shown. */
export const LANGUAGE_NAMES: Record<Language, string> = { en: 'English', nl: 'Nederlands', fr: 'Français' }

/** How dates and numbers are written in each. */
export const LOCALES: Record<Language, string> = { en: 'en-GB', nl: 'nl-NL', fr: 'fr-FR' }

/** The language for a device's language tag such as `nl-BE`: English unless it is one of the others. */
export function deviceLanguage(tag: string | undefined): Language {
  const primary = tag?.toLowerCase().split('-')[0]
  return LANGUAGES.find((language) => language === primary) ?? 'en'
}

/** The one chosen on this device, else the device's own. */
export const language: Language = readStored('language', LANGUAGES, deviceLanguage(globalThis.navigator?.language))

export const locale = LOCALES[language]

export function chooseLanguage(choice: Language, reload: () => void = () => location.reload()): void {
  if (choice === language) return
  writeStored('language', choice)
  reload()
}
