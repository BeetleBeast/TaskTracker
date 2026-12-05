// The service worker. Built on its own into sw.js (see vite.config.ts), which only the built app
// registers: the dev server has none. What it does is decided in offline.ts and notify.ts.

import { createData, createPages, DATA_CACHE, routeFor } from './offline'
import { openFor } from './notify'

/** The app's files of this build, and a name that changes with them. Filled in by the build. */
declare const __SHELL__: string[]
declare const __VERSION__: string

// The few parts of the worker's own types used here: TypeScript's "webworker" library clashes with the DOM's.
type ExtendableEvent = Event & { waitUntil(work: Promise<unknown>): void }
type FetchEvent = ExtendableEvent & { request: Request; respondWith(response: Promise<Response>): void }
type NotificationEvent = ExtendableEvent & { notification: Notification }
type Worker = {
  location: { origin: string }
  skipWaiting(): Promise<void>
  clients: Parameters<typeof openFor>[0] & { claim(): Promise<void> }
  addEventListener(type: 'install' | 'activate', listener: (event: ExtendableEvent) => void): void
  addEventListener(type: 'fetch', listener: (event: FetchEvent) => void): void
  addEventListener(type: 'notificationclick', listener: (event: NotificationEvent) => void): void
}
const worker = self as unknown as Worker

const SHELL_PREFIX = 'tasktracker-app-'
const SHELL_CACHE = SHELL_PREFIX + __VERSION__
const shell = new Set(__SHELL__)

const data = createData({
  fetch: (request) => fetch(request),
  open: () => caches.open(DATA_CACHE),
  forget: () => caches.delete(DATA_CACHE),
  now: () => new Date(),
  timeoutMs: 8000,
  max: 300,
})

const kept = async (path: string) => (await caches.open(SHELL_CACHE)).match(path, { ignoreVary: true })

const pages = createPages({ fetch: (request) => fetch(request), shell: () => kept('/index.html'), timeoutMs: 4000 })

worker.addEventListener('install', (event) => {
  event.waitUntil(
    (async () => {
      const cache = await caches.open(SHELL_CACHE)
      // Past the browser's own cache, which may hold an older index.html.
      await cache.addAll(__SHELL__.map((path) => new Request(path, { cache: 'reload' })))
      await worker.skipWaiting()
    })(),
  )
})

worker.addEventListener('activate', (event) => {
  event.waitUntil(
    (async () => {
      const old = (await caches.keys()).filter((name) => name.startsWith(SHELL_PREFIX) && name !== SHELL_CACHE)
      await Promise.all(old.map((name) => caches.delete(name)))
      await worker.clients.claim()
    })(),
  )
})

worker.addEventListener('fetch', (event) => {
  const { request } = event
  const route = routeFor(request, worker.location.origin, shell)
  if (route === 'data' || route === 'live') {
    event.respondWith(data.respond(request, route === 'data', (work) => event.waitUntil(work)))
  } else if (route === 'page') {
    event.respondWith(pages.respond(request))
  } else if (route === 'file') {
    // Their names change with their contents, so a kept one is never out of date.
    event.respondWith(kept(new URL(request.url).pathname).then((response) => response ?? fetch(request)))
  } else if (route === 'forget') {
    // Before the answer, so that nothing of the last user is left when the next one is signed in.
    event.respondWith(data.forget().then(() => fetch(request)))
  }
})

worker.addEventListener('notificationclick', (event) => {
  event.notification.close()
  const taskId = (event.notification.data as { taskId?: unknown } | null)?.taskId
  event.waitUntil(openFor(worker.clients, typeof taskId === 'number' ? taskId : null))
})
