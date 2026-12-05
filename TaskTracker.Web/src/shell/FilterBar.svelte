<script lang="ts">
  import { countTasks } from '../api/tasks'
  import { OPEN_STATUSES } from '../api/types'
  import CalendarIcon from '../components/CalendarIcon.svelte'
  import { dueLabel, duePresets, isFilterActive, statusLabel, toTaskQuery, SEARCH_DEBOUNCE_MS } from '../lib/filter'
  import { chosenGroupNames, chosenMilestoneName, milestoneOptions } from '../lib/groups'
  import { PRIORITY_PRESETS, priorityFilterLabel } from '../lib/priority'
  import { ALL_STATUSES, STATUS_LABELS } from '../lib/status'
  import GroupChecks from '../popovers/GroupChecks.svelte'
  import Dropdown from '../popovers/task/Dropdown.svelte'
  import { data } from '../state/data.svelte'
  import { boardSort, setBoardSort } from '../state/board-sort.svelte'
  import { clearPart, filter, resetFilter } from '../state/filter.svelte'
  import { view } from '../state/view.svelte'

  // The filter, always in view: one chip per part, applied at once.

  const active = $derived(isFilterActive(filter))
  const groupNames = $derived(chosenGroupNames(filter.groupIds, data.groups, data.archivedGroups))
  const milestones = $derived(milestoneOptions(data.milestones, data.groups))
  const milestoneName = $derived(
    chosenMilestoneName(filter.milestoneId, data.milestones, [...data.groups, ...data.archivedGroups]),
  )
  const due = $derived(dueLabel(filter))
  const presets = duePresets(new Date())

  // How many tasks match, while something is set.
  let matching = $state<number | null>(null)
  $effect(() => {
    void data.revision
    const query = toTaskQuery(filter)
    if (!active) {
      matching = null
      return
    }
    const timer = setTimeout(() => {
      countTasks(query)
        .then((n) => (matching = n))
        .catch(() => (matching = null))
    }, SEARCH_DEBOUNCE_MS)
    return () => clearTimeout(timer)
  })
</script>

{#snippet clear(part: Parameters<typeof clearPart>[0], what: string)}
  <button type="button" class="x" aria-label="Clear {what}" onclick={() => clearPart(part)}>×</button>
{/snippet}

<div class="filters" role="group" aria-label="Filter">
  <span class="part">
    <Dropdown class="chip" filled={filter.statuses.length > 0} title="Filter by status">
      {#snippet label()}{filter.statuses.length ? `Status: ${statusLabel(filter.statuses)}` : 'Status'}{/snippet}
      {#snippet children()}
        <button type="button" class="option" onclick={() => (filter.statuses = [...OPEN_STATUSES])}>All open</button>
        <div class="checks column">
          {#each ALL_STATUSES as status (status)}
            <label><input type="checkbox" value={status} bind:group={filter.statuses} /> {STATUS_LABELS[status]}</label>
          {/each}
        </div>
      {/snippet}
    </Dropdown>
    {#if filter.statuses.length}{@render clear('statuses', 'status')}{/if}
  </span>

  <span class="part">
    <Dropdown class="chip" filled={filter.groupIds.length > 0} title="Filter by group">
      {#snippet label()}<span class="cut">{groupNames.length ? groupNames.join(', ') : 'Groups'}</span>{/snippet}
      {#snippet children()}<GroupChecks bind:selected={filter.groupIds} />{/snippet}
    </Dropdown>
    {#if filter.groupIds.length}{@render clear('groupIds', 'groups')}{/if}
  </span>

  <span class="part">
    <Dropdown class="chip" filled={filter.milestoneId !== null} title="Filter by milestone">
      {#snippet label()}◇ <span class="cut">{milestoneName || 'Milestone'}</span>{/snippet}
      {#snippet children(close)}
        {#if milestones.length === 0}<p class="none">No milestones yet.</p>{/if}
        {#each milestones as { id, label } (id)}
          <button type="button" class="option" role="menuitemradio" aria-checked={filter.milestoneId === id} onclick={() => ((filter.milestoneId = id), close())}>{label}</button>
        {/each}
      {/snippet}
    </Dropdown>
    {#if filter.milestoneId !== null}{@render clear('milestoneId', 'milestone')}{/if}
  </span>

  <span class="part">
    <Dropdown class="chip" filled={due !== ''} title="Filter by due date">
      {#snippet label()}<CalendarIcon /> {due || 'Due'}{/snippet}
      {#snippet children(close)}
        {#each presets as preset (preset.label)}
          <button type="button" class="option" role="menuitemradio" aria-checked={due === preset.label} onclick={() => (Object.assign(filter, preset.set), close())}>{preset.label}</button>
        {/each}
        <div class="range">
          <label>From <input type="date" bind:value={() => filter.dueFrom ?? '', (v) => ((filter.dueFrom = v || null), (filter.overdue = false))} /></label>
          <label>To <input type="date" bind:value={() => filter.dueTo ?? '', (v) => ((filter.dueTo = v || null), (filter.overdue = false))} /></label>
        </div>
      {/snippet}
    </Dropdown>
    {#if due}{@render clear('due', 'due date')}{/if}
  </span>

  <span class="part">
    <Dropdown class="chip" filled={filter.minPriority !== null} title="Filter by priority">
      {#snippet label()}<span aria-hidden="true">⚑</span> {priorityFilterLabel(filter.minPriority) || 'Priority'}{/snippet}
      {#snippet children(close)}
        {#each PRIORITY_PRESETS as preset (preset.min)}
          <button type="button" class="option" role="menuitemradio" aria-checked={filter.minPriority === preset.min} onclick={() => ((filter.minPriority = preset.min), close())}>{preset.label}</button>
        {/each}
      {/snippet}
    </Dropdown>
    {#if filter.minPriority !== null}{@render clear('minPriority', 'priority')}{/if}
  </span>

  {#if active}
    <button type="button" class="link clear-all" onclick={resetFilter}>Clear all</button>
    {#if matching !== null}
      <span class="count" role="status">{matching} {matching === 1 ? 'task matches' : 'tasks match'}</span>
    {/if}
  {/if}

  {#if view.current === 'board'}
    <div class="sort" role="group" aria-label="Sort the Board">
      <span class="sort-label" aria-hidden="true">Sort:</span>
      {#each [['due', 'Due date'], ['priority', 'Priority'], ['manual', 'Manual']] as const as [by, label] (by)}
        <button
          type="button"
          aria-pressed={boardSort.by === by}
          title={by === 'manual' ? 'Your own order: drag cards, or Alt + ↑ / ↓' : undefined}
          onclick={() => setBoardSort(by)}>{label}</button
        >
      {/each}
    </div>
  {/if}

</div>

<style>
  .filters {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.375rem;
    width: 100%;
  }

  .part {
    display: inline-flex;
    align-items: center;
  }

  .filters :global(.chip) {
    display: inline-flex;
    align-items: center;
    gap: 0.3rem;
    max-width: 16rem;
    height: 1.625rem;
    padding: 0 0.625rem;
    font-size: 0.8125rem;
    color: var(--muted);
    background: transparent;
    border: 1px solid var(--border);
    border-radius: 999px;
    white-space: nowrap;
  }

  .filters :global(.chip.filled) {
    color: var(--fg);
    background: var(--bg);
    border-color: var(--accent);
  }

  /* The × sits on the chip's right end. */
  .part:has(.x) :global(.chip) {
    border-radius: 999px 0 0 999px;
    border-right: 0;
  }

  .x {
    height: 1.625rem;
    padding: 0 0.5rem 0 0.25rem;
    line-height: 1;
    color: var(--fg);
    background: var(--bg);
    border: 1px solid var(--accent);
    border-left: 0;
    border-radius: 0 999px 999px 0;
  }

  .cut {
    overflow: hidden;
    text-overflow: ellipsis;
  }

  .clear-all {
    color: var(--accent);
    font-size: 0.8125rem;
  }

  .count {
    margin-left: auto;
    color: var(--muted);
    font-size: 0.8125rem;
  }

  /* At the row's right end, as a small segmented switch. */
  .sort {
    display: inline-flex;
    align-items: center;
    margin-left: auto;
    font-size: 0.8125rem;
  }

  .count + .sort {
    margin-left: 0.5rem;
  }

  .sort-label {
    margin-right: 0.375rem;
    color: var(--muted);
  }

  .sort button {
    height: 1.625rem;
    padding: 0 0.625rem;
    font-size: 0.8125rem;
    color: var(--muted);
    background: transparent;
    border: 1px solid var(--border);
    border-radius: 0;
  }

  .sort button:first-of-type {
    border-radius: 999px 0 0 999px;
  }

  .sort button:last-of-type {
    margin-left: -1px;
    border-radius: 0 999px 999px 0;
  }

  .sort button[aria-pressed='true'] {
    color: var(--fg);
    background: var(--bg);
    border-color: var(--accent);
    /* Over its neighbour's border. */
    position: relative;
  }

  /* On a phone the chips are one line to swipe along, rather than several lines of the screen. */
  @media (max-width: 40rem), (max-height: 30rem) {
    .filters {
      flex-wrap: nowrap;
      overflow-x: auto;
      scrollbar-width: none;
      /* Room for the focus outline, which the scroll box would clip. */
      margin: -3px;
      padding: 3px;
      box-sizing: content-box;
      width: 100%;
    }

    .part,
    .sort,
    .clear-all,
    .count {
      flex: none;
      white-space: nowrap;
    }

    .count,
    .sort,
    .count + .sort {
      margin-left: 0;
    }
  }

  @media (pointer: coarse) {
    .filters :global(.chip),
    .x,
    .sort button {
      height: 2rem;
    }
  }

  .column {
    flex-direction: column;
    max-height: none;
  }

  .range {
    display: grid;
    gap: 0.25rem;
    padding: 0.3rem 0.5rem;
    border-top: 1px solid var(--border);
  }

  .range label {
    display: grid;
    grid-template-columns: 2.5rem 1fr;
    align-items: center;
  }

  .none {
    margin: 0.3rem 0.5rem;
    color: var(--muted);
  }
</style>
