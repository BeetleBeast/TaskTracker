<script lang="ts">
  import { untrack } from 'svelte'
  import { listTasks, type TaskQuery } from '../../api/tasks'
  import type { Status } from '../../api/types'
  import StatusGlyph from '../../components/StatusGlyph.svelte'
  import TaskCard from '../../components/TaskCard.svelte'
  import { columnPager, emptyColumn, type ColumnState } from '../../lib/board'
  import { searchDebounce } from '../../lib/filter'
  import { groupsOf } from '../../lib/groups'
  import { STATUS_LABELS } from '../../lib/status'
  import { data } from '../../state/data.svelte'
  import { filter } from '../../state/filter.svelte'
  import { selected, selectOnClick } from '../../state/selection.svelte'
  import { handleApiError } from '../../state/session.svelte'

  /** `filterKey` is the shared filter's task query as JSON. */
  let { status, filterKey }: { status: Status; filterKey: string } = $props()

  const name = $derived(STATUS_LABELS[status])

  // A column never changes status: the board keys its columns by it.
  let shown = $state.raw<ColumnState>({ column: emptyColumn(untrack(() => status)), failed: false })
  const column = $derived(shown.column)
  // Until a page has arrived, the total is not known.
  const counted = $derived(column.done || column.items.length > 0)

  let pager: ReturnType<typeof columnPager> | undefined
  const debounce = searchDebounce(filter.search)

  $effect(() => {
    // Read so that new data reloads the column.
    void data.revision
    const narrow: TaskQuery = JSON.parse(filterKey)
    let current: typeof pager
    const timer = setTimeout(() => {
      debounce.loaded(narrow)
      current = pager = columnPager(status, narrow, listTasks, (next) => (shown = next), handleApiError)
      current.next()
    }, debounce.delay(narrow))
    return () => {
      clearTimeout(timer)
      current?.stop()
    }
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

<section aria-label={name}>
  <h2>
    <!-- The name is written next to the glyph, so screen readers need it only once. -->
    <span class="glyph" aria-hidden="true"><StatusGlyph {status} /></span>
    <span>{name}</span>
    {#if counted}
      <span class="total">{column.total}</span>
    {/if}
  </h2>

  <div class="scroll">
    <ul>
      {#each column.items as task (task.id)}
        <li>
          <TaskCard
            {task}
            groups={groupsOf(task, data.groups)}
            size="compact"
            selected={selected.has(task.id)}
            onselect={(event) => selectOnClick(task.id, event)}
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
