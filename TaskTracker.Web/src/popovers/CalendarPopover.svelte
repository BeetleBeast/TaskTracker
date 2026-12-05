<script lang="ts">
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
    feed.createdAt ? new Date(feed.createdAt).toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric' }) : '',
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
      copied = 'Copied.'
    } catch {
      // Not allowed over plain http from another machine.
      field?.focus()
      field?.select()
      copied = 'Press Ctrl+C to copy.'
    }
  }
</script>

<div class="calendar" bind:this={root}>
  <p>
    Your open tasks with a due or scheduled date, as a calendar that Google Calendar, Outlook and others can subscribe to.
    One way only: changes made there don’t come back.
  </p>

  {#if feed.loadFailed}
    <p class="error" role="alert">Could not read the calendar feed.</p>
    <button type="button" onclick={() => loadFeed()}>Try again</button>
  {:else if feed.enabled === null}
    <p>Loading…</p>
  {:else if !feed.enabled}
    <p>The feed is off.</p>
    <button type="button" class="primary turn-on" disabled={feed.busy} onclick={make}>Turn on the feed</button>
  {:else}
    {#if feed.url}
      <label class="prop">
        <span>Show</span>
        <select bind:value={feed.dates} onchange={() => (copied = '')}>
          <option value="Both">Due and scheduled dates</option>
          <option value="Due">Due dates only</option>
          <option value="Scheduled">Scheduled dates only</option>
        </select>
      </label>
      <div class="copy">
        <input class="address" type="text" readonly aria-label="Feed address" value={address} bind:this={field} onfocus={(e) => e.currentTarget.select()} />
        <button type="button" onclick={copy}>Copy</button>
      </div>
      <p class="hint" role="status">{copied}</p>
      <p>
        Copy it now: it can’t be shown again after you leave this page. It works like a password, so anyone who has it can read
        those tasks.
      </p>
      {#if onlyOnThisNetwork(feed.url)}
        <p class="warn">
          Google Calendar and Outlook on the web can’t read this address: it only works on this computer or your network. Until
          the server can be reached from the internet, use “Add to calendar” on a task.
        </p>
      {:else}
        <p class="warn">Google Calendar and Outlook on the web can read it only if the server can be reached from the internet.</p>
      {/if}
      <dl>
        <dt>Google Calendar</dt>
        <dd>On a computer: <b>+</b> next to “Other calendars” → From URL → paste → Add calendar.</dd>
        <dt>Outlook on the web</dt>
        <dd>Calendar → Add calendar → Subscribe from web → paste → Import.</dd>
      </dl>
      <p class="hint">Use the same address in both. A change can take a day to appear there.</p>
    {:else}
      <p>The feed is on, since {since}. Its address can’t be shown again; make a new one if you need it.</p>
    {/if}

    {#if confirming}
      <div class="confirm">
        <p>
          {confirming === 'new'
            ? 'Calendars using the old address will stop updating, until you give them the new one.'
            : 'Calendars using the address will stop updating.'}
        </p>
        <button type="button" disabled={feed.busy} onclick={confirming === 'new' ? make : off}>
          {confirming === 'new' ? 'Make a new address' : 'Switch the feed off'}
        </button>
        <button type="button" onclick={() => ask(null)}>Keep it</button>
      </div>
    {:else}
      <div class="actions">
        <button type="button" class="new-address" disabled={feed.busy} onclick={() => ask('new')}>New address…</button>
        <button type="button" class="off" disabled={feed.busy} onclick={() => ask('off')}>Switch off…</button>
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
