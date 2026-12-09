<script lang="ts">
  import type { Milestone } from '../../api/types'
  import ProgressBar from '../../components/ProgressBar.svelte'
  import { dayLabel } from '../../lib/day-picks'
  import { milestoneDays, openMilestones } from '../../lib/dashboard'
  import { forecastNote, paceOf, progressOf } from '../../lib/milestones'
  import { daysBetween } from '../../lib/week'
  import { data } from '../../state/data.svelte'
  import { filter } from '../../state/filter.svelte'
  import { openMilestone, setMilestoneProgress } from '../../state/manage.svelte'
  import { openPopover } from '../../state/popover.svelte'
  import MilestoneTimeline from './MilestoneTimeline.svelte'

  let { now }: { now: Date } = $props()

  const milestones = $derived(openMilestones(data.milestones, filter.milestoneId))
  const groups = $derived(new Map([...data.groups, ...data.archivedGroups].map((g) => [g.id, g])))
  /** Newest first. */
  const reached = $derived(
    data.milestones
      .filter((m) => m.status === 'Reached' && (filter.milestoneId === null || m.id === filter.milestoneId))
      .toSorted((a, b) => (b.reachedAt ?? '').localeCompare(a.reachedAt ?? '')),
  )

  const day = (value: string) => dayLabel(value.slice(0, 10), now)
  const plural = (n: number, word: string) => `${n} ${word}${n === 1 ? '' : 's'}`

  /** "1 day early", "on the day" or "2 days late", for a reached milestone with a target. */
  function reachedNote(m: Milestone): string {
    if (!m.reachedAt) return ''
    const text = ` on ${day(m.reachedAt)}`
    if (!m.targetDate) return text
    const late = daysBetween(m.targetDate.slice(0, 10), m.reachedAt.slice(0, 10))
    if (late === 0) return `${text}, on the day`
    return `${text}, ${plural(Math.abs(late), 'day')} ${late > 0 ? 'late' : 'early'}`
  }

  /** The row a diamond on the timeline was pressed for, lit for a moment. */
  let picked = $state<number | null>(null)
  let unpick: ReturnType<typeof setTimeout> | undefined
  function pick(id: number) {
    const row = document.getElementById(`milestone-row-${id}`)
    row?.scrollIntoView({ block: 'nearest', behavior: 'smooth' })
    row?.querySelector<HTMLElement>('.name')?.focus({ preventScroll: true })
    picked = id
    clearTimeout(unpick)
    unpick = setTimeout(() => (picked = null), 1600)
  }
</script>

{#snippet nameButton(m: Milestone)}
  {@const group = m.groupId === null ? undefined : groups.get(m.groupId)}
  <button type="button" class="name" aria-haspopup="dialog" title="Edit, finish or delete" onclick={(event) => void openMilestone(m.id, event.currentTarget)}>
    {#if group}<span class="group" style:background={group.color ?? 'var(--muted)'} title={group.name}></span>{/if}{m.name}
  </button>
{/snippet}

<section>
  <div class="head">
    <h2 tabindex="-1" data-focus="milestones">Milestones</h2>
    <button type="button" class="link" aria-haspopup="dialog" onclick={(event) => openPopover('milestone', event.currentTarget)}>+ New</button>
  </div>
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
    <MilestoneTimeline {milestones} {now} onpick={pick} />
    <ul>
      {#each milestones as m (m.id)}
        {@const progress = progressOf(m)}
        {@const note = forecastNote(m, now)}
        {@const left = milestoneDays(m.targetDate, now)}
        <li class="row" class:picked={picked === m.id} id="milestone-row-{m.id}">
          <div class="top">
            {@render nameButton(m)}
            {#if m.targetDate}
              <span class="when">{day(m.targetDate)} · <span class:late={left?.endsWith('late')} class="empty">{left}</span></span>
            {:else}
              <span class="when empty">No date</span>
            {/if}
          </div>
          <ProgressBar
            percent={progress.percent}
            manual={progress.manual}
            pace={paceOf(m, now)}
            label="{m.name} progress"
            onset={(value) => void setMilestoneProgress(m, value)}
          />
          <div class="meta">
            {#if progress.manual}
              <span>{progress.percent}% · set by you</span>
              <button type="button" class="link" title="Count progress from its tasks again" onclick={() => void setMilestoneProgress(m, null)}>
                ↺ from tasks ({progress.done} of {progress.total})
              </button>
            {:else if progress.total === 0}
              <span>No tasks yet</span>
            {:else}
              <span>{progress.done} of {plural(progress.total, 'task')} · {progress.percent}%</span>
            {/if}
            {#if note}<span class:late={note.late}>{note.text}</span>{/if}
            {#if m.addedSinceTarget > 0}<span title="Tasks added after the target date was set">+{m.addedSinceTarget} since target set</span>{/if}
          </div>
          {#if m.finishTaskId !== null}
            <div class="meta">
              <span class="pill" title="Finishing this task reaches the milestone">⚑ {m.finishTaskTitle}</span>
              <span>{m.openBesideFinish > 0 ? `waits on ${plural(m.openBesideFinish, 'task')}` : 'ready to finish'}</span>
            </div>
          {/if}
        </li>
      {/each}
    </ul>
  {/if}
  {#if reached.length > 0}
    <details class="more">
      <summary>Reached ({reached.length}) · last: <b>{reached[0].name}</b>{reachedNote(reached[0])}</summary>
      <ul>
        {#each reached as m (m.id)}
          <li class="done">
            {@render nameButton(m)}
            <span class="empty">{m.reachedAt ? `Reached${reachedNote(m)}` : 'Reached'}</span>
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

  .head {
    display: flex;
    align-items: baseline;
    justify-content: space-between;
    gap: 0.5rem;
    margin-bottom: 0.75rem;
  }

  h2 {
    margin: 0;
    font-size: 1rem;
  }

  ul {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    margin: 0;
    padding: 0;
    list-style: none;
  }

  .empty {
    margin: 0;
    color: var(--muted);
  }

  .late,
  .late.empty {
    color: var(--overdue);
  }

  .row {
    display: grid;
    gap: 0.4rem;
    padding: 0.6rem 0.25rem;
    border-top: 1px solid var(--border);
    border-radius: 4px;
    transition: background-color 0.4s;
  }

  .row:first-child {
    border-top: 0;
  }

  .row.picked {
    background: color-mix(in oklch, var(--accent) 12%, transparent);
  }

  .top {
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    gap: 0.25rem 0.5rem;
  }

  .when {
    margin-left: auto;
    font-size: 0.8125rem;
    font-variant-numeric: tabular-nums;
    white-space: nowrap;
  }

  /* A milestone's name reads as text, and opens it. */
  .name {
    padding: 0;
    font-weight: 600;
    text-align: left;
    overflow-wrap: anywhere;
    background: transparent;
    border: 0;
  }

  .name:hover {
    text-decoration: underline;
  }

  .group {
    display: inline-block;
    width: 0.5rem;
    height: 0.5rem;
    margin-right: 0.4rem;
    vertical-align: 0.1em;
    border-radius: 2px;
  }

  .meta {
    display: flex;
    flex-wrap: wrap;
    gap: 0.25rem 0.75rem;
    color: var(--muted);
    font-size: 0.8125rem;
    font-variant-numeric: tabular-nums;
  }

  .pill {
    padding: 0 0.45rem;
    overflow-wrap: anywhere;
    color: var(--fg);
    background: color-mix(in oklch, var(--fg) 8%, transparent);
    border-radius: 99px;
  }

  .link {
    padding: 0;
    color: var(--accent);
    font: inherit;
    background: transparent;
    border: 0;
    cursor: pointer;
  }

  .link:hover {
    text-decoration: underline;
  }

  .more {
    margin-top: 0.5rem;
    padding-top: 0.6rem;
    border-top: 1px solid var(--border);
    font-size: 0.8125rem;
  }

  .more summary {
    color: var(--muted);
    cursor: pointer;
  }

  .more summary b {
    color: var(--fg);
    font-weight: 500;
  }

  .more ul {
    gap: 0.4rem;
    margin-top: 0.5rem;
  }

  .done {
    display: grid;
    overflow-wrap: anywhere;
  }

  .done .name {
    justify-self: start;
    font-weight: 500;
  }
</style>
