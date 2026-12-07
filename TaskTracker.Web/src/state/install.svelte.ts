// Installing the app from the browser. Chromium says when it can be installed and lets a button ask;
// other browsers have it in their own menus.

type PromptEvent = Event & { prompt(): Promise<unknown>; userChoice: Promise<{ outcome: string }> }

const standalone = () =>
  globalThis.matchMedia?.('(display-mode: standalone)').matches === true ||
  (globalThis.navigator as { standalone?: boolean } | undefined)?.standalone === true

export const install = $state({
  /** The browser can be asked to install it. */
  canPrompt: false,
  /** Running as an installed app, or just installed. */
  installed: standalone(),
})

let waiting: PromptEvent | null = null

/** Must run as the page starts: the browser says it only once. */
export function watchInstall(page: EventTarget): void {
  page.addEventListener('beforeinstallprompt', (event) => {
    // In place of the browser's own banner; its menu still offers to install.
    event.preventDefault()
    waiting = event as PromptEvent
    install.canPrompt = true
  })
  page.addEventListener('appinstalled', () => {
    waiting = null
    install.canPrompt = false
    install.installed = true
  })
}

export async function promptInstall(): Promise<void> {
  const event = waiting
  if (!event) return
  // The browser answers only one prompt for each time it said so.
  waiting = null
  install.canPrompt = false
  await event.prompt()
}

if (typeof window !== 'undefined') watchInstall(window)
