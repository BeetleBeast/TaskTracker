// Where the phone app keeps what must survive a restart (the outbox, the last copy of the week): the device's own
// storage through Capacitor Preferences, which the system does not clear the way it may clear a web view's storage.

import { Preferences } from '@capacitor/preferences'

export type KeyValue = {
  get(key: string): Promise<string | null>
  set(key: string, value: string): Promise<void>
}

export const preferences: KeyValue = {
  get: async (key) => (await Preferences.get({ key })).value,
  set: (key, value) => Preferences.set({ key, value }),
}
