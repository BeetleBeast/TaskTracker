<script lang="ts">
  import { onMount } from 'svelte'
  import { addressOf } from '../lib/address'
  import { filter } from '../state/filter.svelte'
  import { openPopover, popover } from '../state/popover.svelte'
  import { requests } from '../state/requests.svelte'
  import { phoneData, session, signOut } from '../state/session.svelte'
  import { chooseTheme, theme, THEME_LABELS, THEMES } from '../state/theme.svelte'
  import { reloadForNextUser } from '../state/view.svelte'
  import CalendarIcon from '../components/CalendarIcon.svelte'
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
    const waiting = phoneData.waiting()
    const kept = waiting === 1 ? '1 task is not sent yet. It stays' : `${waiting} tasks are not sent yet. They stay`
    if (waiting > 0 && !confirm(`${kept} on this phone until you sign in again.`)) return
    // A reload drops the signed-out user's drafts, filter and loaded data before anyone else signs in.
    if (await signOut()) reloadForNextUser()
    else signOutError = 'Could not sign out. Try again.'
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
          onclick={(event) => openPopover('task', event.currentTarget)}>+<span class="words">&nbsp;New task</span></button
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
    </div>

    <div class="end">
      <button
        type="button"
        class="icon-button"
        title="Calendar feed"
        data-popover="calendar"
        aria-haspopup="dialog"
        aria-expanded={popover.open === 'calendar'}
        onclick={(event) => openPopover('calendar', event.currentTarget)}
      >
        <CalendarIcon size={16} />
        <span class="sr-only">Calendar feed</span>
      </button>

      <button
        type="button"
        class="icon-button"
        title="Alerts and app"
        data-popover="app"
        aria-haspopup="dialog"
        aria-expanded={popover.open === 'app'}
        onclick={(event) => openPopover('app', event.currentTarget)}
      >
        <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M3.5 11.25c.9-.9 1-1.9 1-4.25a3.5 3.5 0 0 1 7 0c0 2.35.1 3.35 1 4.25Z" /><path d="M6.75 13.25a1.35 1.35 0 0 0 2.5 0" /></svg>
        <span class="sr-only">Alerts and app</span>
      </button>

      <Dropdown class="icon-button" title="Theme">
        {#snippet label()}
          <svg width="16" height="16" viewBox="0 0 16 16" aria-hidden="true">
            {#if theme.choice === 'light'}
              <g fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"><circle cx="8" cy="8" r="3" /><path d="M8 1.5v1.5M8 13v1.5M1.5 8H3M13 8h1.5M3.4 3.4l1 1M11.6 11.6l1 1M3.4 12.6l1-1M11.6 4.4l1-1" /></g>
            {:else if theme.choice === 'dark'}
              <path d="M13.5 9.6A5.75 5.75 0 0 1 6.4 2.5a5.75 5.75 0 1 0 7.1 7.1Z" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linejoin="round" />
            {:else}
              <circle cx="8" cy="8" r="5.75" fill="none" stroke="currentColor" stroke-width="1.5" /><path d="M8 2.25a5.75 5.75 0 0 1 0 11.5Z" fill="currentColor" />
            {/if}
          </svg>
          <span class="sr-only">Theme: {THEME_LABELS[theme.choice]}</span>
        {/snippet}
        {#snippet children(close)}
          {#each THEMES as choice (choice)}
            <button type="button" class="option" role="menuitemradio" aria-checked={theme.choice === choice} onclick={() => (chooseTheme(choice), close())}>{THEME_LABELS[choice]}</button>
          {/each}
        {/snippet}
      </Dropdown>

      <button
        type="button"
        class="icon-button"
        title="Keyboard shortcuts"
        data-popover="shortcuts"
        aria-haspopup="dialog"
        aria-expanded={popover.open === 'shortcuts'}
        aria-keyshortcuts="?"
        onclick={(event) => openPopover('shortcuts', event.currentTarget)}
      >
        <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" aria-hidden="true"><rect x="1.75" y="4" width="12.5" height="8" rx="1.5" /><path d="M4.5 6.5h.01M7 6.5h.01M9.5 6.5h.01M12 6.5h.01M5.5 9.5h5" stroke-linecap="round" /></svg>
        <span class="sr-only">Keyboard shortcuts</span>
      </button>

      {#if session.accountsOn}
        <Dropdown class="account icon-button" title="Account">
          {#snippet label()}
            <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" aria-hidden="true"><circle cx="8" cy="5.5" r="2.75" /><path d="M2.75 14c.6-2.9 2.7-4.25 5.25-4.25S12.65 11.1 13.25 14" stroke-linecap="round" /></svg>
            {#if requests.waiting.length}<span class="waiting-count" aria-hidden="true">{requests.waiting.length}</span>{/if}
            <span class="sr-only">Account{requests.waiting.length ? `, ${requests.waiting.length} waiting for approval` : ''}</span>
          {/snippet}
          {#snippet children(close)}
            {#if requests.admin}
              <button
                type="button"
                class="option"
                data-popover="requests"
                onclick={(event) => {
                  const opener = bar.querySelector<HTMLElement>('.account')
                  close()
                  openPopover('requests', opener ?? event.currentTarget)
                }}>Waiting for approval{requests.waiting.length ? ` (${requests.waiting.length})` : ''}</button
              >
            {/if}
            <button
              type="button"
              class="option"
              data-popover="password"
              onclick={(event) => {
                const opener = bar.querySelector<HTMLElement>('.account')
                close()
                openPopover('password', opener ?? event.currentTarget)
              }}>Change password</button
            >
            <button
              type="button"
              class="option"
              data-popover="username"
              onclick={(event) => {
                const opener = bar.querySelector<HTMLElement>('.account')
                close()
                openPopover('username', opener ?? event.currentTarget)
              }}>Username</button
            >
            <button type="button" class="option" onclick={onsignout}>Sign out</button>
          {/snippet}
        </Dropdown>
        {#if signOutError}
          <span class="error" role="alert">{signOutError}</span>
        {/if}
      {/if}
    </div>
  </div>
  <FilterBar />
</header>

<style>
  .waiting-count {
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
    gap: 0.25rem;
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

    /* On a phone the icons would otherwise cover the end of the view switcher. */
    .start {
      flex-wrap: wrap;
    }
  }

  .new {
    display: inline-flex;
  }

  /* On a phone: the views with New task beside them, then the search with the icons. The name goes, as
     Dashboard is the same place. */
  @media (max-width: 40rem) {
    /* Flex, not a grid: the icons are wider than New task, and as one column they would squeeze the
       views. */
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
      gap: 0;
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

  :global(.topbar .icon-button) {
    display: grid;
    place-items: center;
    width: 2rem;
    height: 2rem;
    padding: 0;
    color: var(--muted);
    background: transparent;
    border-color: transparent;
    border-radius: 50%;
  }

  :global(.topbar .icon-button:hover) {
    color: var(--fg);
    border-color: var(--border);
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
