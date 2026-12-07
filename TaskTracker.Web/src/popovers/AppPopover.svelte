<script lang="ts">
  import { tick } from 'svelte'
  import { alerts, switchAlertsOff, switchAlertsOn, testAlert } from '../state/alerts.svelte'
  import { install, promptInstall } from '../state/install.svelte'

  // Reminder alerts, and putting the app on this device.

  const secure = globalThis.isSecureContext !== false
  const on = $derived(alerts.on && alerts.permission === 'granted')

  let root: HTMLElement
  let sent = $state(false)

  /** The button that was pressed is gone, and the focus with it. */
  async function focus(selector: string) {
    await tick()
    root.querySelector<HTMLElement>(selector)?.focus()
  }

  async function switchOn() {
    await switchAlertsOn()
    await focus('.test, .switch-on')
  }

  async function switchOff() {
    sent = false
    switchAlertsOff()
    await focus('.switch-on')
  }

  async function test() {
    await testAlert()
    sent = alerts.problem === ''
  }
</script>

<div class="app-settings" bind:this={root}>
  <section>
    <h3>Reminder alerts</h3>
    {#if alerts.permission === 'insecure'}
      <p class="warn">The browser allows alerts only over https or on this computer (localhost). Over plain http on your network they can’t be switched on.</p>
    {:else if alerts.permission === 'unsupported'}
      <p class="warn">This browser has no notifications here. On iPhone and iPad: Share → Add to Home Screen (iOS 16.4 or later), then switch them on in the app opened from there.</p>
    {:else if alerts.permission === 'denied'}
      <p class="warn">Notifications are blocked for this site. Allow them in the browser’s site settings, then come back here.</p>
    {:else if on}
      <p>On, on this device.</p>
      <div class="actions">
        <button type="button" class="test" onclick={test}>Send a test alert</button>
        <button type="button" onclick={switchOff}>Switch off</button>
      </div>
      <p class="hint" role="status">{sent ? 'Sent. Not there? Check that the system allows notifications from your browser.' : ''}</p>
    {:else}
      <p>Get a notification when a task’s reminder comes due.</p>
      <button type="button" class="primary switch-on" onclick={switchOn}>Switch on</button>
    {/if}
    {#if alerts.problem}<p class="error" role="alert">{alerts.problem}</p>{/if}
    <p class="hint">
      Alerts appear only while TaskTracker is open, in a tab or as an app: there is no push server. A phone stops an app left in
      the background after a while. What came due while it was closed shows when you open it, up to a day back. Set reminders on a
      task, under Reminders.
    </p>
  </section>

  <section>
    <h3>Install</h3>
    {#if install.installed}
      <p>Installed: you are using it as an app.</p>
    {:else if install.canPrompt}
      <p>Open it from its own icon, in its own window.</p>
      <button type="button" class="primary" onclick={promptInstall}>Install TaskTracker</button>
    {:else if !secure}
      <p class="warn">Installing needs https, or localhost on this computer.</p>
    {:else}
      <p>
        Use the browser’s menu: “Install app” in Chrome and Edge, or Share → Add to Home Screen on iPhone and iPad. Firefox on a
        computer can’t install web apps.
      </p>
    {/if}
    <p class="hint">
      Away from the server it still opens, showing what you had last looked at, without changes. That stays on this device until
      you sign out.
    </p>
  </section>
</div>

<style>
  .app-settings {
    display: grid;
    gap: 1.25rem;
    font-size: 0.875rem;
  }

  section {
    display: grid;
    gap: 0.5rem;
    justify-items: start;
  }

  h3 {
    margin: 0;
    font-size: 0.75rem;
    font-weight: 600;
    letter-spacing: 0.04em;
    text-transform: uppercase;
    color: var(--muted);
  }

  p {
    margin: 0;
  }

  .actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5rem;
  }

  .warn {
    padding: 0.5rem 0.625rem;
    border: 1px solid var(--border);
    border-radius: 0.4rem;
    background: var(--bg);
  }

  .hint {
    color: var(--muted);
  }

  .hint:empty {
    display: none;
  }
</style>
