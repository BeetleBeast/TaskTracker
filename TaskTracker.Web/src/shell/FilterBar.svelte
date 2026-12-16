<script lang="ts">
  import { countTasks } from '../api/tasks'
  import { t } from '../i18n'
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
  const text = t.shell.filter
  const sorts = (['due', 'priority', 'manual'] as const).map((by) => [by, text.sorts[by]] as const)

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
  <button type="button" class="x" aria-label={what} onclick={() => clearPart(part)}>×</button>
{/snippet}

<div class="filters" role="group" aria-label={text.label}>
  <span class="part">
    <Dropdown class="chip" filled={filter.statuses.length > 0} title={text.byStatus}>
      {#snippet label()}{filter.statuses.length ? text.statusNow(statusLabel(filter.statuses)) : text.status}{/snippet}
      {#snippet children()}
        <button type="button" class="option" onclick={() => (filter.statuses = [...OPEN_STATUSES])}>{text.allOpen}</button>
        <div class="checks column">
          {#each ALL_STATUSES as status (status)}
            <label><input type="checkbox" value={status} bind:group={filter.statuses} /> {STATUS_LABELS[status]}</label>
          {/each}
        </div>
      {/snippet}
    </Dropdown>
    {#if filter.statuses.length}{@render clear('statuses', text.clearStatus)}{/if}
  </span>

  <span class="part">
    <Dropdown class="chip" filled={filter.groupIds.length > 0} title={text.byGroup}>
      {#snippet label()}<span class="cut">{groupNames.length ? groupNames.join(', ') : text.groups}</span>{/snippet}
      {#snippet children()}<GroupChecks bind:selected={filter.groupIds} />{/snippet}
    </Dropdown>
    {#if filter.groupIds.length}{@render clear('groupIds', text.clearGroups)}{/if}
  </span>

  <span class="part">
    <Dropdown class="chip" filled={filter.milestoneId !== null} title={text.byMilestone}>
      {#snippet label()}◇ <span class="cut">{milestoneName || text.milestone}</span>{/snippet}
      {#snippet children(close)}
        {#if milestones.length === 0}<p class="none">{text.noMilestones}</p>{/if}
        {#each milestones as { id, label } (id)}
          <button type="button" class="option" role="menuitemradio" aria-checked={filter.milestoneId === id} onclick={() => ((filter.milestoneId = id), close())}>{label}</button>
        {/each}
      {/snippet}
    </Dropdown>
    {#if filter.milestoneId !== null}{@render clear('milestoneId', text.clearMilestone)}{/if}
  </span>

  <span class="part">
    <Dropdown class="chip" filled={due !== ''} title={text.byDue}>
      {#snippet label()}<CalendarIcon /> {due || text.due}{/snippet}
      {#snippet children(close)}
        {#each presets as preset (preset.label)}
          <button type="button" class="option" role="menuitemradio" aria-checked={due === preset.label} onclick={() => (Object.assign(filter, preset.set), close())}>{preset.label}</button>
        {/each}
        <div class="range">
          <label>{text.from} <input type="date" bind:value={() => filter.dueFrom ?? '', (v) => ((filter.dueFrom = v || null), (filter.overdue = false))} /></label>
          <label>{text.to} <input type="date" bind:value={() => filter.dueTo ?? '', (v) => ((filter.dueTo = v || null), (filter.overdue = false))} /></label>
        </div>
      {/snippet}
    </Dropdown>
    {#if due}{@render clear('due', text.clearDue)}{/if}
  </span>

  <span class="part">
    <Dropdown class="chip" filled={filter.minPriority !== null} title={text.byPriority}>
      {#snippet label()}<span aria-hidden="true">⚑</span> {priorityFilterLabel(filter.minPriority) || text.priority}{/snippet}
      {#snippet children(close)}
        {#each PRIORITY_PRESETS as preset (preset.min)}
          <button type="button" class="option" role="menuitemradio" aria-checked={filter.minPriority === preset.min} onclick={() => ((filter.minPriority = preset.min), close())}>{preset.label}</button>
        {/each}
      {/snippet}
    </Dropdown>
    {#if filter.minPriority !== null}{@render clear('minPriority', text.clearPriority)}{/if}
  </span>

  {#if active}
    <button type="button" class="link clear-all" onclick={resetFilter}>{text.clearAll}</button>
    {#if matching !== null}
      <span class="count" role="status">{text.matches(matching)}</span>
    {/if}
  {/if}

  {#if view.current === 'board'}
    <div class="sort" role="group" aria-label={text.sortBoard}>
      <span class="sort-label" aria-hidden="true">{text.sort}</span>
      {#each sorts as [by, label] (by)}
        <button
          type="button"
          aria-pressed={boardSort.by === by}
          title={by === 'manual' ? text.manualHint : undefined}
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
