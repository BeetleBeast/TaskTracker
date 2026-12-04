<script lang="ts">
  import { tick, untrack } from 'svelte'
  import { listTasks, type TaskQuery } from '../../api/tasks'
  import type { Status, Task } from '../../api/types'
  import StatusGlyph from '../../components/StatusGlyph.svelte'
  import TaskCard from '../../components/TaskCard.svelte'
  import { columnPager, emptyColumn, type ColumnState } from '../../lib/board'
  import { draggedTasks, dropTarget } from '../../lib/board-drag'
  import { searchDebounce } from '../../lib/filter'
  import { groupsOf } from '../../lib/groups'
  import { STATUS_LABELS } from '../../lib/status'
  import { data } from '../../state/data.svelte'
  import { filter } from '../../state/filter.svelte'
  import { selected, selectOnClick } from '../../state/selection.svelte'
  import { moveTasks } from '../../state/status-changes.svelte'
  import { openTask } from '../../state/task-popover.svelte'
  import { handleApiError } from '../../state/session.svelte'

  let {
    status,
    filterKey,
    dragging,
    loaded,
    ondragtasks,
    ondroptasks,
  }: {
    status: Status
    /** The shared filter's task query as JSON. */
    filterKey: string
    /** The tasks under the pointer, if a card is being dragged. */
    dragging: Task[] | null
    /** Every column's loaded tasks: a selection can span columns. */
    loaded: Map<Status, Task[]>
    ondragtasks: (tasks: Task[] | null) => void
    ondroptasks: (status: Status) => void
  } = $props()

  const takes = $derived(dragging !== null && dropTarget(dragging, status).allowed > 0)
  let over = $state(false)

  $effect(() => {
    loaded.set(status, column.items)
  })

  function ondragstart(event: DragEvent, id: number) {
    // Without data some browsers do not start the drag at all.
    event.dataTransfer?.setData('text/plain', String(id))
    ondragtasks(draggedTasks(id, selected, [...loaded.values()].flat()))
  }

  function ondragover(event: DragEvent) {
    if (!takes) return
    // Says that a drop is welcome here.
    event.preventDefault()
    over = true
  }

  function ondrop(event: DragEvent) {
    event.preventDefault()
    over = false
    ondroptasks(status)
  }

  const name = $derived(STATUS_LABELS[status])

  // A column never changes status: the board keys its columns by it.
  let shown = $state.raw<ColumnState>({ column: emptyColumn(untrack(() => status)), failed: false })
  const column = $derived(shown.column)
  // Until a page has arrived, the total is not known.
  const counted = $derived(column.done || column.items.length > 0)

  let pager: ReturnType<typeof columnPager> | undefined
  const debounce = searchDebounce(filter.search)
  /** The filter of the cards shown. */
  let shownFor = ''

  $effect(() => {
    // Read so that new data reloads the column.
    void data.revision
    const narrow: TaskQuery = JSON.parse(filterKey)
    const key = filterKey
    let current: typeof pager
    const timer = setTimeout(() => {
      debounce.loaded(narrow)
      // Only new data, not a new filter, keeps the cards while they reload.
      const kept = key === shownFor ? shown.column : undefined
      shownFor = key
      current = pager = columnPager(status, narrow, listTasks, (next) => (shown = next), handleApiError, kept)
      current.next()
    }, debounce.delay(narrow))
    return () => {
      clearTimeout(timer)
      current?.stop()
    }
  })

  let section: HTMLElement
  let list = $state<HTMLUListElement>()

  // A card that leaves the column takes the keyboard focus with it, so the card now in its place gets
  // it, or the column when there is none.
  $effect.pre(() => {
    void column.items
    const held = untrack(() => list)
    const card = held?.contains(document.activeElement) ? document.activeElement!.closest('li') : null
    if (!held || !card) return
    const at = [...held.children].indexOf(card)
    void tick().then(() => {
      // Focus that went somewhere is left there.
      if (document.activeElement !== document.body) return
      const next = card.isConnected ? card : held.children[Math.min(at, held.children.length - 1)]
      const target = next?.querySelector<HTMLElement>('[role="button"]') ?? section
      target?.focus()
    })
  })

  // An observer reports only changes, except when it starts. The element it watches is removed while a
  // page loads, so each page gets a new observer, which asks again if the end is still in view.
  function watchEnd(end: Element) {
    const observer = new IntersectionObserver((entries) => {
      if (entries.some((entry) => entry.isIntersecting)) pager?.next()
    })
    observer.observe(end)
    return () => observer.disconnect()
  }
</script>

<section
  bind:this={section}
  tabindex="-1"
  aria-label={name}
  class={{ takes: takes && over, refuses: dragging !== null && !takes }}
  {ondragover}
  ondragleave={(event) => !event.currentTarget.contains(event.relatedTarget as Node | null) && (over = false)}
  {ondrop}
>
  <h2>
    <!-- The name is written next to the glyph, so screen readers need it only once. -->
    <span class="glyph" aria-hidden="true"><StatusGlyph {status} /></span>
    <span>{name}</span>
    {#if counted}
      <span class="total">{column.total}</span>
    {/if}
  </h2>

  <div class="scroll">
    <ul bind:this={list}>
      {#each column.items as task (task.id)}
        <li draggable="true" ondragstart={(event) => ondragstart(event, task.id)} ondragend={() => ondragtasks(null)}>
          <TaskCard
            {task}
            groups={groupsOf(task, data.groups)}
            size="compact"
            selected={selected.has(task.id)}
            onselect={(event) => selectOnClick(task.id, event)}
            onopen={(card) => void openTask(task.id, card, undefined, task)}
            oncomplete={() => void moveTasks([task], 'Done')}
          />
        </li>
      {/each}
    </ul>

    {#if shown.failed}
      <p class="error" role="alert">Could not load.</p>
      <button type="button" onclick={() => pager?.next()}>Retry</button>
    {:else if !column.done}
      {#if column.loading || column.items.length === 0}
        <p class="muted">Loading…</p>
      {/if}
      {#if !column.loading}
        <div class="end" {@attach watchEnd}></div>
      {/if}
    {:else if column.items.length === 0}
      <p class="muted">No tasks.</p>
    {/if}
  </div>
</section>

<style>
  section {
    display: flex;
    flex-direction: column;
    min-width: 0;
    min-height: 0;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
  }

  /* Where the dragged cards would land, and where they cannot. */
  section.takes {
    border: 2px dashed var(--accent);
  }

  section.refuses {
    opacity: 0.55;
  }

  h2 {
    display: flex;
    align-items: center;
    gap: 0.375rem;
    margin: 0;
    padding: 0.5rem 0.75rem;
    font-size: 1rem;
    border-bottom: 1px solid var(--border);
  }

  .glyph {
    display: flex;
  }

  .total {
    margin-left: auto;
    font-weight: 400;
  }

  .total,
  .muted {
    color: var(--muted);
  }

  /* The padding leaves room for the selection ring and focus outline, which scrolling would clip. */
  .scroll {
    flex: 1;
    min-height: 0;
    overflow-y: auto;
    padding: 0.5rem;
  }

  ul {
    display: grid;
    /* An automatic track would grow to the width of the longest title. */
    grid-template-columns: minmax(0, 1fr);
    gap: 0.5rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  p {
    margin: 0.5rem 0;
  }

  .end {
    height: 1px;
  }
</style>
