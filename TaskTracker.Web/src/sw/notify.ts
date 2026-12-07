// What a click on a reminder does. The worker sends OPEN_TASK to the app; state/alerts.svelte.ts hears it.

export const OPEN_TASK = 'tasktracker:open-task'

type Client = { focus(): Promise<unknown>; postMessage(message: unknown): void }
type Clients = {
  matchAll(options: { type: 'window'; includeUncontrolled: boolean }): Promise<readonly Client[]>
  openWindow(url: string): Promise<unknown>
}

/** Brings the app forward, or opens it, showing the reminded task if there is just the one. */
export async function openFor(clients: Clients, taskId: number | null): Promise<void> {
  const [open] = await clients.matchAll({ type: 'window', includeUncontrolled: true })
  if (!open) {
    await clients.openWindow(taskId === null ? '/' : `/?task=${taskId}`)
    return
  }
  await open.focus()
  if (taskId !== null) open.postMessage({ type: OPEN_TASK, taskId })
}
