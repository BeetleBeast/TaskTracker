// Dates, numbers and lists the way the chosen language writes them, whatever the device's own settings are.

import { locale } from './language'

export const formatDate = (date: Date, options: Intl.DateTimeFormatOptions): string => date.toLocaleDateString(locale, options)
export const formatTime = (date: Date, options: Intl.DateTimeFormatOptions): string => date.toLocaleTimeString(locale, options)
export const formatDateTime = (date: Date, options: Intl.DateTimeFormatOptions): string => date.toLocaleString(locale, options)
export const formatNumber = (value: number): string => value.toLocaleString(locale)

const conjunction = new Intl.ListFormat(locale, { type: 'conjunction' })
/** `a, b and c`, in the chosen language. */
export const list = (items: readonly string[]): string => conjunction.format(items)
