<script lang="ts">
  import { tick, untrack } from 'svelte'
  import { t } from '../../i18n'
  import { listTasks, type TaskQuery } from '../../api/tasks'
  import type { Status, Task } from '../../api/types'
  import StatusGlyph from '../../components/StatusGlyph.svelte'
  import TaskCard from '../../components/TaskCard.svelte'
  import { columnPager, emptyColumn, type ColumnState } from '../../lib/board'
  import { draggedTasks, dropTarget } from '../../lib/board-drag'
  import { arrange, MANUAL_MAX, neighbourMove, reorderTarget, type Row } from '../../lib/manual-order'
  import { searchDebounce } from '../../lib/filter'
  import { groupsOf } from '../../lib/groups'
  import { STATUS_LABELS } from '../../lib/status'
  import { boardCards } from '../../state/board-cards.svelte'
  import { manual, manualColumn } from '../../state/board-manual.svelte'
  import { data } from '../../state/data.svelte'
  import { filter } from '../../state/filter.svelte'
  import { selected, selectOnClick } from '../../state/selection.svelte'
  import { reorderTask } from '../../state/status-changes.svelte'
  import { openTaskMenu } from '../../state/task-menu.svelte'
  import { editTask, openTask } from '../../state/task-popover.svelte'
  import { handleApiError } from '../../state/session.svelte'

  let {
    status,
    filterKey,
    dragging,
    ondragtasks,
    ondroptasks,
  }: {
    status: Status
    /** The shared filter's task query as JSON. */
    filterKey: string
    /** The tasks under the pointer, if a card is being dragged. */
    dragging: Task[] | null
    ondragtasks: (tasks: Task[] | null) => void
    ondroptasks: (status: Status) => void
  } = $props()

  const takes = $derived(dragging !== null && dropTarget(dragging, status).allowed > 0)
  let over = $state(false)

  function ondragstart(event: DragEvent, id: number) {
    // Without data some browsers do not start the drag at all.
    event.dataTransfer?.setData('text/plain', String(id))
    ondragtasks(draggedTasks(id, selected, [...boardCards.values()].flat()))
  }

  function ondragover(event: DragEvent) {
    // In the gaps between rows a drop goes where the line is.
    if (reordering) {
      if (target) event.preventDefault()
      return
    }
    if (!takes) return
    // Says that a drop is welcome here.
    event.preventDefault()
    over = true
  }

  function ondrop(event: DragEvent) {
    event.preventDefault()
    over = false
    if (!reordering) return ondroptasks(status)
    const [task, place] = [reordering, target?.request]
    target = null
    ondragtasks(null)
    if (place) void reorderTask(task, place)
  }

  const name = $derived(STATUS_LABELS[status])

  // A column never changes status: the board keys its columns by it.
  let shown = $state.raw<ColumnState>({ column: emptyColumn(untrack(() => status)), failed: false })
  const column = $derived(shown.column)

  /** Whether the cards are in the order the user gave them, which a drag within the column changes. */
  const byHand = $derived((JSON.parse(filterKey) as TaskQuery).sort === 'Rank')
  /** The one card of this column being dragged, when that reorders it. */
  const reordering = $derived(
    byHand && dragging?.length === 1 && column.items.some((t) => t.id === dragging[0].id) ? dragging[0] : null,
  )
  let target = $state.raw<ReturnType<typeof reorderTarget>>(null)

  $effect(() => {
    if (!dragging) target = null
  })

  const lookup = (id: number) => column.items.find((t) => t.id === id) ?? manual.known.get(id)

  function overRow(event: DragEvent & { currentTarget: HTMLElement }, row: Row) {
    if (!reordering) return
    // The column must not take it as a place the row refused.
    event.stopPropagation()
    const box = event.currentTarget.getBoundingClientRect()
    target = reorderTarget(reordering, row.task.id, event.clientY < box.top + box.height / 2, lookup)
    if (target) event.preventDefault()
  }

  function onkeyrow(event: KeyboardEvent, task: Task) {
    const by = event.key === 'ArrowUp' ? -1 : event.key === 'ArrowDown' ? 1 : 0
    if (!byHand || !by || !event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return
    event.preventDefault()
    const place = neighbourMove(rows, task.id, by)
    if (place) void reorderTask(task, place)
  }

  $effect(() => {
    boardCards.set(status, column.items)
    return () => void boardCards.delete(status)
  })

  const rows = $derived<Row[]>(
    byHand
      ? arrange(column.items, (id) => manual.known.get(id))
      : column.items.map((task) => ({ task, depth: 0, heading: false })),
  )
  /** The row the drop line is drawn at: above it, or below the last of the block it goes after. */
  const line = $derived.by(() => {
    const at = target ? rows.findIndex((r) => r.task.id === target!.anchor) : -1
    if (at < 0) return null
    if ('before' in target!.request) return { at, below: false }
    let end = at
    while (end + 1 < rows.length && rows[end + 1].depth > rows[at].depth) end++
    return { at: end, below: true }
  })
  // Until a page has arrived, the total is not known.
  const counted = $derived(column.done || column.items.length > 0)

  let pager: ReturnType<typeof columnPager> | undefined
  const debounce = searchDebounce(filter.search)
  /** The filter of the cards shown. */
  let shownFor = ''

  $effect(() => {
    // Read so that new data reloads the column.
    const revision = data.revision
    const narrow: TaskQuery = JSON.parse(filterKey)
    const key = filterKey
    let current: typeof pager
    const timer = setTimeout(() => {
      debounce.loaded(narrow)
      // Only new data, not a new filter, keeps the cards while they reload.
      const kept = key === shownFor ? shown.column : undefined
      shownFor = key
      const fetchPage = narrow.sort === 'Rank' ? () => manualColumn(narrow, status, revision) : listTasks
      current = pager = columnPager(status, narrow, fetchPage, (next) => (shown = next), handleApiError, kept)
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
    void rows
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
  class={{ takes: takes && over && !reordering, refuses: dragging !== null && !takes && !reordering }}
  {ondragover}
  ondragleave={(event) => {
    if (event.currentTarget.contains(event.relatedTarget as Node | null)) return
    over = false
    target = null
  }}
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
      {#each rows as row, i (row.task.id)}
        {@const task = row.task}
        <!-- The keys are those of the card inside, which has the focus. -->
        <!-- svelte-ignore a11y_no_noninteractive_element_interactions -->
        <li
          class={{ above: line?.at === i && !line.below, below: line?.at === i && line.below, sub: row.depth > 0 }}
          style:--depth={Math.min(row.depth, 3)}
          data-task-id={row.heading ? undefined : task.id}
          draggable={row.heading ? undefined : 'true'}
          ondragstart={(event) => ondragstart(event, task.id)}
          ondragend={() => ondragtasks(null)}
          ondragover={(event) => overRow(event, row)}
          onkeydown={(event) => !row.heading && onkeyrow(event, task)}
        >
          {#if row.heading}
            <!-- The parent is in another column, or filtered out. -->
            <button type="button" class="parent" title={task.title} onclick={(event) => void openTask(task.id, event.currentTarget, undefined, task)}>
              {task.title}<span class="sr-only">{t.views.parentBelow}</span>
            </button>
          {:else}
            <TaskCard
              {task}
              groups={groupsOf(task, data.groups)}
              size="compact"
              selected={selected.has(task.id)}
              onselect={(event) => selectOnClick(task.id, event)}
              onopen={(card) => void openTask(task.id, card, undefined, task)}
              onedit={(card) => void editTask(task.id, card, undefined, task)}
              onmenu={(event, card) => openTaskMenu(event, card, task, [...boardCards.values()].flat())}
              touchSelects
            />
          {/if}
        </li>
      {/each}
    </ul>

    {#if shown.failed}
      <p class="error" role="alert">{t.views.columnFailed}</p>
      <button type="button" onclick={() => pager?.next()}>{t.views.retry}</button>
    {:else if !column.done}
      {#if column.loading || column.items.length === 0}
        <p class="muted">{t.form.loading}</p>
      {/if}
      {#if !column.loading}
        <div class="end" {@attach watchEnd}></div>
      {/if}
    {:else if column.items.length === 0}
      <p class="muted">{t.views.noTasks}</p>
    {/if}
    {#if byHand && manual.truncated}
      <p class="muted">{t.views.manualLimit(MANUAL_MAX)}</p>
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

  li {
    position: relative;
    margin-left: calc(var(--depth, 0) * 0.9rem);
  }

  /* Picked up by a finger. */
  li:global([data-lifted]) {
    opacity: 0.55;
    outline: 2px dashed var(--accent);
    outline-offset: 1px;
    border-radius: 0.4rem;
  }

  li.sub::before {
    content: '';
    position: absolute;
    top: 0;
    bottom: 0;
    left: -0.5rem;
    border-left: 2px solid var(--border);
  }

  /* Where a card dragged within the column would go. */
  li.above::after,
  li.below::after {
    content: '';
    position: absolute;
    right: 0;
    left: 0;
    height: 3px;
    background: var(--accent);
    border-radius: 2px;
  }

  li.above::after {
    top: -0.35rem;
  }

  li.below::after {
    bottom: -0.35rem;
  }

  .parent {
    max-width: 100%;
    overflow: hidden;
    padding: 0.125rem 0.25rem;
    text-overflow: ellipsis;
    white-space: nowrap;
    font-size: 0.875rem;
    color: var(--muted);
    background: transparent;
    border: 0;
  }

  p {
    margin: 0.5rem 0;
  }

  .end {
    height: 1px;
  }
</style>
