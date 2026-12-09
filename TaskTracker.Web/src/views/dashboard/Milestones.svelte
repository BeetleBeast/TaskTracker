<script lang="ts">
  import type { Milestone } from '../../api/types'
  import { dayLabel } from '../../lib/day-picks'
  import { milestoneDays, milestonePercent, openMilestones } from '../../lib/dashboard'
  import { milestoneOptions } from '../../lib/groups'
  import { data } from '../../state/data.svelte'
  import { filter } from '../../state/filter.svelte'
  import { openMilestone } from '../../state/manage.svelte'

  let {
    now,
    progress,
  }: {
    now: Date
    /** Done and open task counts per milestone, as far as they are loaded. */
    progress: ReadonlyMap<number, { done: number; open: number }> | null
  } = $props()

  const milestones = $derived(openMilestones(data.milestones, filter.milestoneId))
  const allGroups = $derived([...data.groups, ...data.archivedGroups])
  const byId = $derived(new Map(data.milestones.map((m) => [m.id, m])))
  const reached = $derived(
    data.milestones.filter((m) => m.status === 'Reached' && (filter.milestoneId === null || m.id === filter.milestoneId)),
  )

  /** "Active · 9 Dec · 3 days left" under a milestone's name. */
  function milestoneNote(m: Milestone): string {
    if (m.status === 'Reached') return m.reachedAt ? `Reached ${dayLabel(m.reachedAt.slice(0, 10))}` : 'Reached'
    if (!m.targetDate) return m.status
    return [m.status, dayLabel(m.targetDate.slice(0, 10)), milestoneDays(m.targetDate, now)].join(' · ')
  }
</script>

{#snippet milestoneName(id: number, label: string)}
  <button type="button" class="name" aria-haspopup="dialog" title="Edit, reach or delete" onclick={(event) => void openMilestone(id, event.currentTarget)}>{label}</button>
{/snippet}

<section>
  <h2 tabindex="-1" data-focus="milestones">Milestones</h2>
  {#if milestones.length === 0}
    <p class="empty">
      {#if data.loading}
        Loading…
      {:else if filter.milestoneId === null}
        No open milestones.
      {:else}
        The filtered milestone is not open.
      {/if}
    </p>
  {:else}
    <ul>
      {#each milestoneOptions(milestones, data.groups) as { id, label } (id)}
        {@const done = progress?.get(id)}
        {@const milestone = byId.get(id)}
        <li class="milestone">
          {@render milestoneName(id, label)}
          {#if milestone}<span class="empty">{milestoneNote(milestone)}</span>{/if}
          {#if done}
            {@const percent = milestonePercent(done.done, done.open)}
            <span class="empty">{percent}% ({done.done} of {done.done + done.open} done)</span>
            <progress max="100" value={percent} aria-label="{label} progress"></progress>
          {:else}
            <span class="empty">Loading…</span>
          {/if}
        </li>
      {/each}
    </ul>
  {/if}
  {#if reached.length > 0}
    <details class="more">
      <summary>Reached ({reached.length})</summary>
      <ul>
        {#each milestoneOptions(reached, allGroups) as { id, label } (id)}
          <li class="milestone">
            {@render milestoneName(id, label)}
            <span class="empty">{milestoneNote(byId.get(id)!)}</span>
          </li>
        {/each}
      </ul>
    </details>
  {/if}
</section>

<style>
  section {
    min-width: 0;
  }

  h2 {
    margin: 0 0 0.5rem;
    font-size: 1rem;
  }

  ul {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    gap: 0.5rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  .empty {
    margin: 0;
    color: var(--muted);
  }

  .milestone {
    display: grid;
    overflow-wrap: anywhere;
  }

  progress {
    width: 100%;
    accent-color: var(--status-Done);
  }

  /* A milestone's name reads as text, and opens it. */
  .name {
    justify-self: start;
    padding: 0;
    text-align: left;
    overflow-wrap: anywhere;
    background: transparent;
    border: 0;
  }

  .name:hover {
    text-decoration: underline;
  }

  .more {
    margin-top: 0.75rem;
  }

  .more summary {
    color: var(--muted);
    cursor: pointer;
  }

  .more ul {
    margin-top: 0.5rem;
  }
</style>
