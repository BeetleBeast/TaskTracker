// What differs in the phone app's build (`npm run build:phone`, vite mode "phone"): it runs from the app itself
// (https://localhost in Capacitor), so it calls the API at its full address, and it knows its bundle version.

/** Set by vite.config.ts: the bundle's build time (`yyyyMMdd.HHmm`, see version.ts); empty outside the phone build. */
declare const __BUNDLE_VERSION__: string

/** Running as the phone app's screens. */
export const isPhone: boolean = import.meta.env.MODE === 'phone'

/** Where the API is: '' (the same origin) on the web, `https://<your domain>` in the phone app. */
export const apiBase: string = isPhone ? (import.meta.env.VITE_API_BASE ?? '') : ''

/** This bundle's version, for the update check. */
export const bundleVersion: string = __BUNDLE_VERSION__
