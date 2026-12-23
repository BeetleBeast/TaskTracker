<script lang="ts">
  import { onMount } from 'svelte'
  import { t } from '../i18n'
  import { addressOf } from '../lib/address'
  import { filter } from '../state/filter.svelte'
  import { openPopover, popover, type PopoverKind } from '../state/popover.svelte'
  import { requests } from '../state/requests.svelte'
  import { session } from '../state/session.svelte'
  import Dropdown from '../popovers/task/Dropdown.svelte'
  import FilterBar from './FilterBar.svelte'
  import MainMenu from './MainMenu.svelte'
  import SearchBox from './SearchBox.svelte'
  import ViewSwitcher from './ViewSwitcher.svelte'

  const addMore = [
    { kind: 'group', label: t.shell.group, key: 'G' },
    { kind: 'milestone', label: t.shell.milestone, key: 'M' },
  ] as const

  /** Opened from the menu at the end of the bar, whose button gets the focus back. */
  const inMenu: readonly PopoverKind[] = ['requests', 'app', 'calendar', 'shortcuts', 'username', 'password']

  const menuName = $derived(session.accountsOn ? t.shell.accountAndPreferences : t.shell.preferences)
  const initial = $derived(session.accountsOn ? session.email.charAt(0).toUpperCase() : '')

  let bar: HTMLElement
  let search: SearchBox
  let height = $state(0)

  // The popover sits under the bar, whose height changes when the buttons wrap.
  $effect(() => document.documentElement.style.setProperty('--topbar-height', `${height}px`))

  // After signing in again this bar is new: give a still-open popover its new button, so focus can return there.
  onMount(() => {
    if (popover.open && !popover.opener?.isConnected) {
      popover.opener = bar.querySelector<HTMLElement>(inMenu.includes(popover.open) ? '.main-menu' : `[data-popover="${popover.open}"]`)
    }
  })

  function onkeydown(event: KeyboardEvent) {
    if (!event.ctrlKey || event.altKey || event.key.toLowerCase() !== 'k') return
    event.preventDefault()
    search.focus()
  }
</script>

<svelte:window {onkeydown} />

<header class="topbar" bind:this={bar} bind:offsetHeight={height}>
  <div class="row">
    <div class="start">
      <a class="home" href={addressOf('dashboard', filter)}>TaskTracker</a>
      <ViewSwitcher />
    </div>

    <div class="middle">
      <SearchBox bind:this={search} />

      <span class="new">
        <button
          type="button"
          class="new-task"
          data-popover="task"
          aria-haspopup="dialog"
          aria-expanded={popover.open === 'task'}
          aria-keyshortcuts="N"
          onclick={(event) => openPopover('task', event.currentTarget)}>+<span class="words">&nbsp;{t.shell.newTask}</span></button
        >
        <Dropdown class="new-more" title={t.shell.addMore}>
          {#snippet label()}<span aria-hidden="true">▾</span><span class="sr-only">{t.shell.addMore}</span>{/snippet}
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
    </div>

    <div class="end">
      <Dropdown class="main-menu icon-button" title={menuName} tall>
        {#snippet label()}
          {#if initial}
            <span class="initial" aria-hidden="true">{initial}</span>
          {:else if session.accountsOn}
            <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" aria-hidden="true"><circle cx="8" cy="5.5" r="2.75" /><path d="M2.75 14c.6-2.9 2.7-4.25 5.25-4.25S12.65 11.1 13.25 14" stroke-linecap="round" /></svg>
          {:else}
            <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="3" /><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-2.8 1.17V21a2 2 0 1 1-4 0v-.09a1.65 1.65 0 0 0-2.9-1.18l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06A1.65 1.65 0 0 0 3.09 14H3a2 2 0 1 1 0-4h.09a1.65 1.65 0 0 0 1.18-2.9l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06A1.65 1.65 0 0 0 10 3.09V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 2.9 1.18l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06A1.65 1.65 0 0 0 20.91 10H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1Z" /></svg>
          {/if}
          {#if session.accountsOn && requests.waiting.length}<span class="waiting-count" aria-hidden="true">{requests.waiting.length}</span>{/if}
          <span class="sr-only">{session.accountsOn && requests.waiting.length ? t.shell.accountWaiting(requests.waiting.length) : menuName}</span>
        {/snippet}
        {#snippet children(close)}
          <MainMenu
            {close}
            onopen={(kind) => {
              close()
              openPopover(kind, bar.querySelector<HTMLElement>('.main-menu'))
            }}
          />
        {/snippet}
      </Dropdown>
    </div>
  </div>
  <FilterBar />
</header>

<style>
  .initial {
    font-size: 0.875rem;
    font-weight: 600;
    line-height: 1;
  }

  /* On the button's corner, so the initial stays in the middle. */
  .waiting-count {
    position: absolute;
    top: -0.375rem;
    right: -0.375rem;
    box-sizing: border-box;
    min-width: 1rem;
    padding: 0 0.25rem;
    border-radius: 1rem;
    background: var(--accent);
    color: var(--bg);
    font-size: 0.625rem;
    font-weight: 600;
    line-height: 1rem;
  }

  /* Search and New task in the middle of the bar, the rest at its ends. Equal side columns keep the
     middle centred on the page, not between whatever happens to be on either side; neither side is
     ever cut off. */
  .row {
    display: grid;
    grid-template-columns: minmax(max-content, 1fr) minmax(0, 36rem) minmax(max-content, 1fr);
    align-items: center;
    gap: 0.625rem;
    width: 100%;
  }

  .start,
  .middle,
  .end {
    display: flex;
    align-items: center;
    gap: 0.625rem;
    min-width: 0;
  }

  .end {
    justify-content: flex-end;
  }

  .middle :global(.search) {
    flex: 1 1 auto;
    min-width: 0;
  }

  /* Too narrow for three columns: everything on its own lines, as wide as the bar. */
  @media (max-width: 62rem) {
    .row {
      grid-template-columns: 1fr auto;
    }

    .middle {
      grid-column: 1 / -1;
      grid-row: 2;
    }

    /* On a narrow window the menu button would otherwise cover the end of the view switcher. */
    .start {
      flex-wrap: wrap;
    }
  }

  .new {
    display: inline-flex;
  }

  /* On a phone: the views with New task beside them, then the search with the menu. The name goes, as
     Dashboard is the same place. */
  @media (max-width: 40rem) {
    /* Flex, not a grid: New task and the menu button differ in width, and need not share a column. */
    .row {
      display: flex;
      flex-wrap: wrap;
      gap: 0.1875rem 0.375rem;
    }

    /* The line break between the two rows. */
    .row::after {
      content: '';
      order: 2;
      width: 100%;
    }

    .start,
    .middle {
      display: contents;
    }

    .home {
      display: none;
    }

    .start :global(.view-switcher) {
      flex: 1;
      min-width: 0;
    }

    /* Less padding, or the last view is cut off on the narrowest phones. */
    .start :global(.view-switcher button) {
      flex: 1;
      padding-inline: 0.375rem;
    }

    .middle :global(.search) {
      order: 3;
      flex: 1;
      min-width: 0;
      max-width: none;
    }

    .new {
      order: 1;
    }

    .end {
      order: 4;
    }

    /* Still its name to a screen reader. */
    .words {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip-path: inset(50%);
      white-space: nowrap;
    }

    .new-task {
      min-width: 2.75rem;
      font-size: 1.125rem;
      line-height: 1;
    }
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

  :global(.topbar .main-menu) {
    position: relative;
    display: grid;
    place-items: center;
    width: 2.25rem;
    height: 2.25rem;
    padding: 0;
    color: var(--fg);
    background: color-mix(in oklab, var(--accent) 16%, var(--bg));
    border-color: color-mix(in oklab, var(--accent) 35%, var(--border));
    border-radius: 50%;
  }

  :global(.topbar .main-menu:hover),
  :global(.topbar .main-menu[aria-expanded='true']) {
    border-color: var(--accent);
  }
</style>
