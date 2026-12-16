<script lang="ts">
  import { onDestroy } from 'svelte'
  import { t } from '../../i18n'
  import FirstSteps from '../../components/FirstSteps.svelte'
  import type { Status, Task } from '../../api/types'
  import { BOARD_STATUSES, sortQuery } from '../../lib/board'
  import { toTaskQuery } from '../../lib/filter'
  import { selectedCards } from '../../state/board-cards.svelte'
  import { forgetManual } from '../../state/board-manual.svelte'
  import { boardSort } from '../../state/board-sort.svelte'
  import { filter } from '../../state/filter.svelte'
  import { changes } from '../../state/group-changes.svelte'
  import { askWait, moveTasks } from '../../state/status-changes.svelte'
  import { draggedTasks, dropTarget } from '../../lib/board-drag'
  import { selected, toggle } from '../../state/selection.svelte'
  import BoardColumn from './BoardColumn.svelte'
  import { touchBoard } from './touch-board'

  // As text, so that a change which leaves the query the same does not reload the columns.
  // The sort rides along with the filter: a change of either loads the columns again.
  const filterKey = $derived(JSON.stringify({ ...toTaskQuery(filter), ...sortQuery(boardSort.by) }))

  let dragging = $state.raw<Task[] | null>(null)
  /** The Done area shows a moment later: changing the page as a drag starts can cancel it. */
  let doneShown = $state(false)
  let overDone = $state(false)

  /** The bar for the selected cards sits below the columns, which make room for it. */
  const barShown = $derived(selectedCards().length > 0)

  // What was said about adding to a group is said here; it is old news by the next visit, as is what
  // the Manual sort loaded.
  onDestroy(() => {
    changes.message = ''
    forgetManual()
  })

  // A finger drags as the mouse does; holding without moving selects, which takes Ctrl with a mouse.
  const fingers = touchBoard(
    (id) => draggedTasks(id, selected, selectedCards()).length || 1,
    (id) => toggle(id),
  )

  function ondragtasks(tasks: Task[] | null) {
    dragging = tasks
    overDone = false
    if (!tasks) doneShown = false
    else requestAnimationFrame(() => (doneShown = dragging !== null))
  }

  function ondroptasks(status: Status) {
    const tasks = dragging
    ondragtasks(null)
    if (!tasks || dropTarget(tasks, status).allowed === 0) return
    // Asked about only those that can wait; a drop has no opener to give the focus back to.
    if (status === 'Waiting') askWait(tasks.filter((t) => dropTarget([t], status).allowed > 0), null)
    else void moveTasks(tasks, status)
  }
</script>

<FirstSteps />

<div class={['board', { 'with-bar': barShown }]} {@attach fingers}>
  {#each BOARD_STATUSES as status (status)}
    <BoardColumn {status} {filterKey} {dragging} {ondragtasks} {ondroptasks} />
  {/each}
</div>

{#if doneShown && dragging && dropTarget(dragging, 'Done').allowed > 0}
  <!-- Dragging is for the pointer only; Complete in a card's menu does the same from the keyboard. -->
  <div
    class={['done', { over: overDone }]}
    role="group"
    aria-label={t.views.dropToComplete}
    ondragover={(event) => {
      event.preventDefault()
      overDone = true
    }}
    ondragleave={() => (overDone = false)}
    ondrop={(event) => {
      event.preventDefault()
      ondroptasks('Done')
    }}
  >
    ✓ {t.views.dropToComplete}
  </div>
{/if}

<style>
  .done {
    position: fixed;
    bottom: 1rem;
    left: 50%;
    /* Above the notice of the last move, which sits in the same place. */
    z-index: 40;
    transform: translateX(-50%);
    width: min(28rem, 100% - 2rem);
    box-sizing: border-box;
    padding: 1rem;
    text-align: center;
    background: var(--surface);
    border: 2px dashed var(--border);
    border-radius: 0.6rem;
    box-shadow: 0 0.5rem 1.5rem rgb(0 0 0 / 0.35);
  }

  .done.over {
    border-color: var(--accent);
  }

  /* The board fills the window below the top bar (and above the phone app's tab bar, --bottom-bar), so that each
     column scrolls by itself and the page has nothing left to scroll. */
  .board {
    display: grid;
    grid-auto-flow: column;
    grid-auto-columns: minmax(14rem, 1fr);
    grid-template-rows: minmax(0, 1fr);
    gap: 0.75rem;
    height: calc(100dvh - var(--topbar-height, 3.5rem) - var(--bottom-bar, 0px) - 2rem);
    min-height: 16rem;
    overflow-x: auto;
  }

  .board.with-bar {
    height: calc(100dvh - var(--topbar-height, 3.5rem) - var(--bottom-bar, 0px) - 5.5rem);
  }

  /* On a phone one column fills most of the screen, with the next one's edge showing, and stops there. */
  @media (max-width: 40rem) {
    .board {
      grid-auto-columns: min(82vw, 20rem);
      gap: 0.5rem;
      scroll-snap-type: x proximity;
    }

    .board > :global(section) {
      scroll-snap-align: center;
    }

    /* Or it would pull back while a dragged card scrolls the columns. */
    .board:global([data-dragging]) {
      scroll-snap-type: none;
    }

    .board.with-bar {
      height: calc(100dvh - var(--topbar-height, 3.5rem) - var(--bottom-bar, 0px) - 8rem);
    }
  }
</style>
