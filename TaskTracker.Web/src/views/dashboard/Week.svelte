<script lang="ts">
  import type { Snippet } from 'svelte'
  import { t } from '../../i18n'
  import type { Task } from '../../api/types'
  import { dayName, type Week } from '../../lib/week'
  import PlanCard from './PlanCard.svelte'

  let {
    week,
    now,
    offset,
    offline,
    onoffset,
    listed,
    dragging,
    drag,
    ondroptasks,
    between,
  }: {
    week: Week
    now: Date
    offset: number
    /** Offline only the current week is there, and it cannot be changed. */
    offline: boolean
    onoffset: (offset: number) => void
    listed: () => Task[]
    /** The cards being dragged, if any. Every day takes them. */
    dragging: Task[] | null
    /** Without it nothing can be dragged. */
    drag?: { start: (event: DragEvent, id: number) => void; end: () => void }
    ondroptasks: (day: string) => void
    /** Shown between the overdue tasks and the days. */
    between?: Snippet
  } = $props()

  /** The day the cards are over. */
  let over = $state<string | null>(null)

  const first = $derived(week.days[0].day)
  const last = $derived(week.days[6].day)
  const heading = $derived(offset === 0 ? t.views.thisWeek : t.views.range(dayName(first, true), dayName(last, true)))

  function label(day: string, index: number): string {
    return offset === 0 && index === 0 ? t.tasks.days.today : dayName(day, false)
  }
</script>

<section class="week" aria-label={t.views.yourWeek}>
  {#if week.overdue.length > 0}
    <div class="strip" role="group" aria-label={t.tasks.card.overdue} data-day="overdue">
      <h2><span aria-hidden="true">!</span> {t.views.overdueCount(week.overdue.length)}</h2>
      <ul>
        {#each week.overdue as task (task.id)}
          <PlanCard {task} {now} shownOn={null} {listed} {drag} />
        {/each}
      </ul>
    </div>
  {/if}

  {@render between?.()}

  <div class="nav">
    <button type="button" aria-label={t.views.previousWeek} disabled={offline || offset === 0} onclick={() => onoffset(offset - 1)}>‹</button>
    <h2>{heading}</h2>
    <button type="button" aria-label={t.views.nextWeek} disabled={offline} onclick={() => onoffset(offset + 1)}>›</button>
  </div>

  <ol class="days">
    {#each week.days as { day, tasks }, index (day)}
      <li
        class={['day', { takes: dragging !== null && over === day }]}
        data-day={day}
        ondragover={(event) => {
          if (!dragging) return
          // Says that a drop is welcome here.
          event.preventDefault()
          over = day
        }}
        ondragleave={(event) => {
          if (!event.currentTarget.contains(event.relatedTarget as Node | null)) over = null
        }}
        ondrop={(event) => {
          event.preventDefault()
          over = null
          ondroptasks(day)
        }}
      >
        <h3>{label(day, index)}</h3>
        <ul>
          {#each tasks as task (task.id)}
            <PlanCard {task} {now} shownOn={day} {listed} {drag} />
          {/each}
        </ul>
      </li>
    {/each}
  </ol>
</section>

<style>
  .week {
    display: grid;
    gap: 0.75rem;
    min-width: 0;
  }

  h2,
  h3 {
    margin: 0;
    font-size: 1rem;
  }

  h3 {
    font-size: 0.875rem;
    color: var(--muted);
  }

  .strip {
    padding: 0.5rem 0.75rem;
    border: 1px solid var(--overdue);
    border-radius: 0.6rem;
  }

  .strip h2 {
    margin-bottom: 0.5rem;
    color: var(--overdue);
  }

  .strip ul {
    grid-template-columns: repeat(auto-fill, minmax(min(14rem, 100%), 1fr));
  }

  .nav {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 0.5rem;
  }

  ul,
  ol {
    display: grid;
    gap: 0.5rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  ul {
    grid-template-columns: minmax(0, 1fr);
  }

  /* Seven columns; narrower than 48rem the days stack as a list. */
  .days {
    grid-template-columns: minmax(0, 1fr);
    align-items: start;
  }

  .day {
    display: grid;
    gap: 0.375rem;
    align-content: start;
    min-width: 0;
    min-height: 3rem;
    padding: 0.375rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
  }

  /* Where the dragged cards would land. */
  .day.takes {
    border: 1px dashed var(--accent);
    box-shadow: 0 0 0 1px var(--accent);
  }

  @media (min-width: 48rem) {
    .days {
      grid-template-columns: repeat(7, minmax(0, 1fr));
    }

    .day {
      min-height: 8rem;
    }
  }
</style>
