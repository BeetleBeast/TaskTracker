<script lang="ts">
  import { t } from '../i18n'
  import { formatDate } from '../i18n/format'
  import { onMount, tick } from 'svelte'
  import { feedAddress, onlyOnThisNetwork } from '../lib/calendar'
  import { feed, loadFeed, newFeedAddress, switchFeedOff } from '../state/calendar.svelte'

  // The calendar feed: switch it on or off, and copy its address into a calendar app.

  let confirming = $state<'new' | 'off' | null>(null)
  let copied = $state('')
  let root: HTMLElement
  let field = $state<HTMLInputElement>()

  const address = $derived(feed.url ? feedAddress(feed.url, feed.dates) : '')
  const since = $derived(
    feed.createdAt ? formatDate(new Date(feed.createdAt), { day: 'numeric', month: 'short', year: 'numeric' }) : '',
  )

  onMount(() => void loadFeed())

  /** The button that was pressed is gone, and the focus with it. */
  async function focus(selector: string) {
    await tick()
    root.querySelector<HTMLElement>(selector)?.focus()
  }

  async function make() {
    confirming = null
    copied = ''
    await newFeedAddress()
    await focus('.address, .turn-on, .new-address')
    field?.select()
  }

  async function off() {
    confirming = null
    await switchFeedOff()
    await focus('.turn-on, .off')
  }

  function ask(what: 'new' | 'off' | null) {
    confirming = what
    void focus(what ? '.confirm button' : '.new-address')
  }

  async function copy() {
    try {
      await navigator.clipboard.writeText(address)
      copied = t.manage.copied
    } catch {
      // Not allowed over plain http from another machine.
      field?.focus()
      field?.select()
      copied = t.manage.pressCopy
    }
  }
</script>

<div class="calendar" bind:this={root}>
  <p>{t.manage.feedIntro}</p>

  {#if feed.loadFailed}
    <p class="error" role="alert">{t.manage.feedUnread}</p>
    <button type="button" onclick={() => loadFeed()}>{t.manage.tryAgain}</button>
  {:else if feed.enabled === null}
    <p>{t.form.loading}</p>
  {:else if !feed.enabled}
    <p>{t.manage.feedOff}</p>
    <button type="button" class="primary turn-on" disabled={feed.busy} onclick={make}>{t.manage.turnOn}</button>
  {:else}
    {#if feed.url}
      <label class="prop">
        <span>{t.manage.show}</span>
        <select bind:value={feed.dates} onchange={() => (copied = '')}>
          <option value="Both">{t.manage.dueAndScheduled}</option>
          <option value="Due">{t.manage.dueOnly}</option>
          <option value="Scheduled">{t.manage.scheduledOnly}</option>
        </select>
      </label>
      <div class="copy">
        <input class="address" type="text" readonly aria-label={t.manage.feedAddress} value={address} bind:this={field} onfocus={(e) => e.currentTarget.select()} />
        <button type="button" onclick={copy}>{t.manage.copy}</button>
      </div>
      <p class="hint" role="status">{copied}</p>
      <p>{t.manage.copyNow}</p>
      {#if onlyOnThisNetwork(feed.url)}
        <p class="warn">{t.manage.onlyLocal}</p>
      {:else}
        <p class="warn">{t.manage.ifReachable}</p>
      {/if}
      <dl>
        <dt>{t.form.googleCalendar}</dt>
        <dd>{t.manage.onComputer} <b>+</b> {t.manage.googleSteps}</dd>
        <dt>{t.manage.outlookWeb}</dt>
        <dd>{t.manage.outlookSteps}</dd>
      </dl>
      <p class="hint">{t.manage.sameAddress}</p>
    {:else}
      <p>{t.manage.feedOnSince(since)}</p>
    {/if}

    {#if confirming}
      <div class="confirm">
        <p>
          {confirming === 'new'
            ? t.manage.oldStops
            : t.manage.addressStops}
        </p>
        <button type="button" disabled={feed.busy} onclick={confirming === 'new' ? make : off}>
          {confirming === 'new' ? t.manage.makeNew : t.manage.switchOff}
        </button>
        <button type="button" onclick={() => ask(null)}>{t.manage.keepIt}</button>
      </div>
    {:else}
      <div class="actions">
        <button type="button" class="new-address" disabled={feed.busy} onclick={() => ask('new')}>{t.manage.newAddress}</button>
        <button type="button" class="off" disabled={feed.busy} onclick={() => ask('off')}>{t.manage.switchOffMore}</button>
      </div>
    {/if}
  {/if}

  {#if feed.problem}<p class="error" role="alert">{feed.problem}</p>{/if}
</div>

<style>
  .calendar {
    display: grid;
    gap: 0.625rem;
    justify-items: start;
    font-size: 0.875rem;
  }

  p,
  dl,
  dd {
    margin: 0;
  }

  .prop,
  .copy {
    justify-self: stretch;
  }

  .copy {
    display: flex;
    gap: 0.5rem;
  }

  .address {
    flex: 1;
    min-width: 0;
    font-family: ui-monospace, monospace;
  }

  .warn {
    padding: 0.5rem 0.625rem;
    border: 1px solid var(--border);
    border-radius: 0.4rem;
    background: var(--bg);
  }

  dt {
    font-weight: 600;
  }

  dd {
    margin-bottom: 0.375rem;
    color: var(--muted);
  }

  .hint {
    color: var(--muted);
  }

  .hint:empty {
    display: none;
  }

  .actions,
  .confirm {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5rem;
  }

  .confirm p {
    flex-basis: 100%;
  }

  .primary {
    font-weight: 600;
    color: var(--bg);
    background: var(--accent);
    border-color: var(--accent);
  }
</style>
