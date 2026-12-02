<script lang="ts">
  import { onMount } from 'svelte'
  import { isFilterActive } from '../lib/filter'
  import { viewHash } from '../lib/view'
  import { filter } from '../state/filter.svelte'
  import { openPopover, popover } from '../state/popover.svelte'
  import { session, signOut } from '../state/session.svelte'
  import { ui } from '../state/ui.svelte'
  import { view } from '../state/view.svelte'
  import ViewSwitcher from './ViewSwitcher.svelte'

  const addButtons = [
    { kind: 'task', label: '+ Task' },
    { kind: 'group', label: '+ Group' },
    { kind: 'milestone', label: '+ Milestone' },
  ] as const

  let bar: HTMLElement
  let search: HTMLInputElement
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
  <a class="home" href={viewHash('dashboard')}>TaskTracker</a>

  {#each addButtons as { kind, label } (kind)}
    <button
      type="button"
      data-popover={kind}
      aria-haspopup="dialog"
      aria-expanded={popover.open === kind}
      onclick={(event) => openPopover(kind, event.currentTarget)}
    >
      {label}
    </button>
  {/each}

  {#if view.current === 'groups'}
    <button type="button" aria-pressed={ui.keyOpen} onclick={() => (ui.keyOpen = !ui.keyOpen)}>Group key</button>
  {/if}

  <input
    type="search"
    aria-label="Search tasks"
    aria-keyshortcuts="Control+K"
    placeholder="Search (Ctrl+K)"
    bind:this={search}
    bind:value={filter.search}
  />

  <button
    type="button"
    data-popover="filter"
    aria-haspopup="dialog"
    aria-expanded={popover.open === 'filter'}
    onclick={(event) => openPopover('filter', event.currentTarget)}
  >
    Filter
    {#if isFilterActive(filter)}
      <span class="dot" aria-hidden="true"></span>
      <span class="sr-only">(active)</span>
    {/if}
  </button>

  <ViewSwitcher />

  {#if session.accountsOn}
    <button type="button" onclick={onsignout}>Sign out</button>
    {#if signOutError}
      <span class="error" role="alert">{signOutError}</span>
    {/if}
  {/if}
</header>
