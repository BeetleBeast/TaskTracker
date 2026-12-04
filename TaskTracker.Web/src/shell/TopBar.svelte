<script lang="ts">
  import { onMount } from 'svelte'
  import { viewHash } from '../lib/view'
  import { openPopover, popover } from '../state/popover.svelte'
  import { session, signOut } from '../state/session.svelte'
  import Dropdown from '../popovers/task/Dropdown.svelte'
  import FilterBar from './FilterBar.svelte'
  import SearchBox from './SearchBox.svelte'
  import ViewSwitcher from './ViewSwitcher.svelte'

  const addMore = [
    { kind: 'group', label: 'Group', key: 'G' },
    { kind: 'milestone', label: 'Milestone', key: 'M' },
  ] as const

  let bar: HTMLElement
  let search: SearchBox
  let height = $state(0)
  let signOutError = $state('')

  // The popover sits under the bar, whose height changes when the buttons wrap.
  $effect(() => document.documentElement.style.setProperty('--topbar-height', `${height}px`))

  // After signing in again this bar is new: give a still-open popover its new button, so focus can return there.
  onMount(() => {
    if (popover.open && !popover.opener?.isConnected) {
      popover.opener = bar.querySelector<HTMLElement>(`[data-popover="${popover.open}"]`)
    }
  })

  function onkeydown(event: KeyboardEvent) {
    if (!event.ctrlKey || event.altKey || event.key.toLowerCase() !== 'k') return
    event.preventDefault()
    search.focus()
  }

  async function onsignout() {
    signOutError = ''
    // A reload drops the signed-out user's drafts, filter and loaded data before anyone else signs in.
    if (await signOut()) location.reload()
    else signOutError = 'Could not sign out. Try again.'
  }
</script>

<svelte:window {onkeydown} />

<header class="topbar" bind:this={bar} bind:offsetHeight={height}>
  <div class="row">
    <a class="home" href={viewHash('dashboard')}>TaskTracker</a>
    <ViewSwitcher />
    <SearchBox bind:this={search} />

    <span class="new">
      <button
        type="button"
        class="new-task"
        data-popover="task"
        aria-haspopup="dialog"
        aria-expanded={popover.open === 'task'}
        aria-keyshortcuts="N"
        onclick={(event) => openPopover('task', event.currentTarget)}>+ New task</button
      >
      <Dropdown class="new-more" title="Add a group or milestone">
        {#snippet label()}<span aria-hidden="true">▾</span><span class="sr-only">Add a group or milestone</span>{/snippet}
        {#snippet children(close)}
          {#each addMore as { kind, label, key } (kind)}
            <button
              type="button"
              class="option"
              data-popover={kind}
              onclick={(event) => {
                const opener = bar.querySelector<HTMLElement>('.new-more')
                close()
                openPopover(kind, opener ?? event.currentTarget)
              }}>{label} <span class="hint">{key}</span></button
            >
          {/each}
        {/snippet}
      </Dropdown>
    </span>

    {#if session.accountsOn}
      <Dropdown class="account" title="Account">
        {#snippet label()}<svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" aria-hidden="true"><circle cx="8" cy="5.5" r="2.75" /><path d="M2.75 14c.6-2.9 2.7-4.25 5.25-4.25S12.65 11.1 13.25 14" stroke-linecap="round" /></svg><span class="sr-only">Account</span>{/snippet}
        {#snippet children()}
          <button type="button" class="option" onclick={onsignout}>Sign out</button>
        {/snippet}
      </Dropdown>
      {#if signOutError}
        <span class="error" role="alert">{signOutError}</span>
      {/if}
    {/if}
  </div>
  <FilterBar />
</header>

<style>
  .row {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.625rem;
    width: 100%;
  }

  .row :global(.search) {
    flex: 1 1 14rem;
  }

  .new {
    display: inline-flex;
  }

  .new-task,
  .new :global(.new-more) {
    font-weight: 600;
    color: var(--bg);
    background: var(--accent);
    border-color: var(--accent);
  }

  .new-task {
    border-radius: 0.4rem 0 0 0.4rem;
  }

  .new :global(.new-more) {
    padding-inline: 0.45rem;
    border-left-color: color-mix(in oklab, var(--bg) 35%, var(--accent));
    border-radius: 0 0.4rem 0.4rem 0;
  }

  :global(.topbar .account) {
    display: grid;
    place-items: center;
    width: 2rem;
    height: 2rem;
    padding: 0;
    color: var(--muted);
    border-radius: 50%;
  }
</style>
