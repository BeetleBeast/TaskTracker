<script lang="ts">
  import { onMount } from 'svelte'
  import Login from './account/Login.svelte'
  import TaskMenu from './components/TaskMenu.svelte'
  import Toast from './components/Toast.svelte'
  import { isTextEntry } from './lib/group-map/drag'
  import ConnectionProblem from './shell/ConnectionProblem.svelte'
  import PopoverHost from './shell/PopoverHost.svelte'
  import ShortcutTip from './shell/ShortcutTip.svelte'
  import TopBar from './shell/TopBar.svelte'
  import { startAlerts } from './state/alerts.svelte'
  import { bump, data, loadReference } from './state/data.svelte'
  import { openPopover, popover } from './state/popover.svelte'
  import { startRefresh, uiBusy } from './state/refresh.svelte'
  import { changes, undoChange } from './state/group-changes.svelte'
  import { health } from './state/health.svelte'
  import { loadRequests } from './state/requests.svelte'
  import { clearOnEscape } from './state/selection.svelte'
  import { live } from './state/live'
  import { reloadShared } from './state/sharing.svelte'
  import { checkSignedIn, session, signedIn } from './state/session.svelte'
  import { statusNotice, undoMove } from './state/status-changes.svelte'
  import { view, writeAddress } from './state/view.svelte'
  import Board from './views/board/Board.svelte'
  import SelectionBar from './views/board/SelectionBar.svelte'
  import Dashboard from './views/dashboard/Dashboard.svelte'
  import GroupMap from './views/group-map/GroupMap.svelte'

  function load() {
    // A failure is shown below, from data.loadError.
    loadReference().catch((e) => console.error('Could not load groups and milestones.', e))
  }

  // Who is waiting for approval: the server gives that to the admin's account only.
  function loadWaiting() {
    if (session.accountsOn) void loadRequests()
  }

  function onsignedin(email: string) {
    signedIn(email)
    load()
    loadWaiting()
    bump()
  }

  function onkeydown(event: KeyboardEvent) {
    const typing = event.target instanceof Element && isTextEntry(event.target)
    clearOnEscape(event, { typing, popover: popover.open !== null })
    // N adds a task, G a group and M a milestone, from anywhere but a text box or an open window. On
    // the Map, G already adds the selected tasks to a group.
    // ? lists the shortcuts. It takes Shift on most keyboards, so it is checked on its own.
    if (event.key === '?' && !event.ctrlKey && !event.metaKey && !event.altKey && !typing && popover.open === null && !event.defaultPrevented) {
      event.preventDefault()
      openPopover('shortcuts', document.querySelector<HTMLElement>('[data-popover="shortcuts"]'))
      return
    }
    const plain = !event.ctrlKey && !event.metaKey && !event.altKey && !event.shiftKey && !event.repeat
    if (!plain || typing || popover.open !== null || event.defaultPrevented) return
    const kind = ({ n: 'task', g: 'group', m: 'milestone' } as const)[event.key.toLowerCase() as 'n' | 'g' | 'm']
    if (!kind || (kind === 'group' && view.current === 'groups')) return
    event.preventDefault()
    const opener = document.querySelector<HTMLElement>(kind === 'task' ? '[data-popover="task"]' : '.new-more')
    openPopover(kind, opener)
  }

  // Keeps the filter in the address.
  $effect(() => writeAddress())

  onMount(() => {
    void checkSignedIn().then(loadWaiting)
    load()
    const stopAlerts = startAlerts()
    const stopRefresh = startRefresh({
      // What others changed in a shared project. A failure waits for the next minute.
      changes: live.subscribe,
      reload: () => {
        loadWaiting()
        return reloadShared().catch((e) => console.warn('Could not read everything again.', e))
      },
      busy: () => session.needsLogin || uiBusy(),
    })
    return () => {
      stopAlerts()
      stopRefresh()
    }
  })
</script>

<svelte:window {onkeydown} />

{#if session.needsLogin}
  <ConnectionProblem retry={false} />
  <Login {onsignedin} />
{:else}
  <TopBar />
  <main>
    <ConnectionProblem />
    <!-- The message above says more than this one would. -->
    {#if data.loadError && !health.problem}<p class="error" role="alert">{data.loadError}</p>{/if}
    {#if view.current === 'board'}
      <Board />
    {:else if view.current === 'groups'}
      <GroupMap />
    {:else}
      <Dashboard />
    {/if}
  </main>
  <PopoverHost />
  <TaskMenu />
  <ShortcutTip />
  <div class="notice">
    <!-- The Map says this itself, where it also takes Ctrl+Z. -->
    {#if view.current !== 'groups'}
      <Toast
        message={changes.message}
        lasting={changes.busy}
        onundo={changes.undoable ? () => void undoChange() : undefined}
      />
    {/if}
    <Toast
      message={statusNotice.message}
      lasting={statusNotice.busy}
      onundo={statusNotice.undoable ? () => void undoMove() : undefined}
    />
    {#if view.current === 'board'}<SelectionBar />{/if}
  </div>
{/if}
