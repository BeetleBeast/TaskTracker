import { mount } from 'svelte'
import './app.css'
import App from './App.svelte'
import { language } from './i18n/language'
import { isPhone } from './phone/config'
import { bump, loadReference } from './state/data.svelte'
// Sets a chosen theme before the app is drawn.
import './state/theme.svelte'

// The phone app (vite mode "phone") has its own shell and no service worker: it carries its files itself. It is
// loaded only in that build (isPhone is fixed at build time), so the web app never carries Capacitor or the outbox.
// Screen readers and the browser's own translation offer go by it.
document.documentElement.lang = language
const target = document.getElementById('app')!
// MODE, not isPhone: Vite writes MODE in as text, so the web build drops this branch and the phone files with it.
const app =
  import.meta.env.MODE === 'phone' ? mount((await import('./phone/PhoneApp.svelte')).default, { target }) : mount(App, { target })

// Only the built web app has a service worker (sw/sw.ts): it keeps the app readable without the server.
// Browsers allow one only over https or on localhost.
if (import.meta.env.PROD && !isPhone && 'serviceWorker' in navigator) {
  // What the first visit read before the worker took over was not kept, so it is read once more.
  if (!navigator.serviceWorker.controller) {
    navigator.serviceWorker.addEventListener(
      'controllerchange',
      () => {
        bump()
        loadReference().catch((e) => console.warn('Could not load groups and milestones.', e))
      },
      { once: true },
    )
  }
  navigator.serviceWorker.register('/sw.js').catch((e) => console.warn('Could not start offline support.', e))
}

export default app
