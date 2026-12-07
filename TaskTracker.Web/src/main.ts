import { mount } from 'svelte'
import './app.css'
import App from './App.svelte'
import { bump, loadReference } from './state/data.svelte'
// Hears early that the app can be installed.
import './state/install.svelte'
// Sets a chosen theme before the app is drawn.
import './state/theme.svelte'

const app = mount(App, {
  target: document.getElementById('app')!,
})

// Only the built app has a service worker (sw/sw.ts): it keeps the app readable without the server.
// Browsers allow one only over https or on localhost.
if (import.meta.env.PROD && 'serviceWorker' in navigator) {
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
