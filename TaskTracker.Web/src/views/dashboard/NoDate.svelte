<script lang="ts">
  import type { Task } from '../../api/types'
  import { t } from '../../i18n'
  import { UNDATED_FEW } from '../../lib/dashboard'
  import { canDropOnNoDate } from '../../lib/week'
  import PlanCard from './PlanCard.svelte'

  let {
    tasks,
    hidden,
    now,
    listed,
    all = $bindable(false),
    dragging,
    drag,
    ondroptasks,
  }: {
    tasks: Task[]
    /** How many the request could not return. */
    hidden: number
    now: Date
    listed: () => Task[]
    all?: boolean
    /** The cards being dragged, if any. */
    dragging: Task[] | null
    drag?: { start: (event: DragEvent, id: number) => void; end: () => void }
    ondroptasks: () => void
  } = $props()

  /** Only tasks without a due or follow-up date: the others would still be shown by it. */
  const takes = $derived(dragging !== null && dragging.some(canDropOnNoDate))
  let over = $state(false)

  const shown = $derived(all ? tasks : tasks.slice(0, UNDATED_FEW))
</script>

<section
  data-day="none"
  role="group"
  aria-label={t.form.noDate}
  class={{ takes: takes && over }}
  ondragover={(event) => {
    if (!takes) return
    event.preventDefault()
    over = true
  }}
  ondragleave={(event) => {
    if (!event.currentTarget.contains(event.relatedTarget as Node | null)) over = false
  }}
  ondrop={(event) => {
    event.preventDefault()
    over = false
    ondroptasks()
  }}
>
  <h2>{t.form.noDate}</h2>
  {#if tasks.length === 0}
    <p class="empty">{t.views.everyHasDay}</p>
  {:else}
    <ul>
      {#each shown as task (task.id)}
        <PlanCard {task} {now} shownOn={null} {listed} {drag} />
      {/each}
    </ul>
    {#if tasks.length > UNDATED_FEW}
      <button type="button" class="link" onclick={() => (all = !all)}>{all ? t.views.showFewer : t.views.showAll(tasks.length)}</button>
    {/if}
    {#if hidden > 0}
      <p class="empty">{t.manage.showingOf(tasks.length, tasks.length + hidden)}</p>
    {/if}
  {/if}
</section>

<style>
  section {
    min-width: 0;
  }

  section.takes {
    outline: 2px dashed var(--accent);
    outline-offset: 0.25rem;
  }

  h2 {
    margin: 0 0 0.5rem;
    font-size: 1rem;
  }

  ul {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(min(14rem, 100%), 1fr));
    gap: 0.5rem;
    margin: 0 0 0.5rem;
    padding: 0;
    list-style: none;
  }

  .empty {
    margin: 0;
    color: var(--muted);
  }
</style>
