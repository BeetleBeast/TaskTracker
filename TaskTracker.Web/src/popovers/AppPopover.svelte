<script lang="ts">
  import { tick } from 'svelte'
  import { t } from '../i18n'
  import { about } from '../phone/about.svelte'
  import { bundleVersion, isPhone } from '../phone/config'
  import { alerts, switchAlertsOff, switchAlertsOn, testAlert } from '../state/alerts.svelte'

  // Reminder alerts.

  const on = $derived(alerts.on && alerts.permission === 'granted')
  const text = t.shell.app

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

  /** Phone app only: look for newer screens now. Loaded on demand, so the web app never loads the native side. */
  async function checkForUpdates() {
    // MODE is written in at build time: the web build drops the import below.
    if (import.meta.env.MODE !== 'phone') return
    const { checkNow } = await import('../phone/native')
    const result = await checkNow()
    if (result === 'unavailable') about.result = text.updatesNeedApp
  }

  async function test() {
    await testAlert()
    sent = alerts.problem === ''
  }
</script>

<div class="app-settings" bind:this={root}>
  <section>
    <h3>{text.alerts}</h3>
    {#if alerts.permission === 'insecure'}
      <p class="warn">{text.insecure}</p>
    {:else if alerts.permission === 'unsupported'}
      <p class="warn">{text.unsupported}</p>
    {:else if alerts.permission === 'denied'}
      <p class="warn">{text.denied}</p>
    {:else if on}
      <p>{text.on}</p>
      <div class="actions">
        <button type="button" class="test" onclick={test}>{text.test}</button>
        <button type="button" onclick={switchOff}>{text.switchOff}</button>
      </div>
      <p class="hint" role="status">{sent ? text.sent : ''}</p>
    {:else}
      <p>{text.off}</p>
      <button type="button" class="primary switch-on" onclick={switchOn}>{text.switchOn}</button>
    {/if}
    {#if alerts.problem}<p class="error" role="alert">{alerts.problem}</p>{/if}
    <p class="hint">{text.limits}</p>
  </section>
  {#if isPhone}
    <section>
      <h3>{text.about}</h3>
      <p class="hint">{text.versions(about.shell, bundleVersion)}</p>
      <button type="button" disabled={about.checking} onclick={checkForUpdates}>{about.checking ? text.checking : text.check}</button>
      <p class="hint" role="status">{about.result}</p>
    </section>
  {/if}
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
