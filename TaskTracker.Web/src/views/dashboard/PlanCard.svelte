<script lang="ts">
  import type { Task } from '../../api/types'
  import TaskCard from '../../components/TaskCard.svelte'
  import { groupsOf } from '../../lib/groups'
  import { dueLine, placementOf } from '../../lib/week'
  import { data } from '../../state/data.svelte'
  import { selected, selectOnClick } from '../../state/selection.svelte'
  import { openTaskMenu } from '../../state/task-menu.svelte'
  import { editTask, openTask } from '../../state/task-popover.svelte'

  let {
    task,
    now,
    shownOn,
    listed,
    drag,
  }: {
    task: Task
    now: Date
    /** The day of the column it is in, or null in the overdue strip. */
    shownOn: string | null
    /** Every task with a card on the page: a menu on a selected card acts on these only. */
    listed: () => Task[]
    /** What a mouse drag of the card does; without it the card cannot be dragged (offline, the Overdue strip aside). */
    drag?: { start: (event: DragEvent, id: number) => void; end: () => void }
  } = $props()

  const line = $derived(dueLine(task, shownOn, now))
  const place = $derived(placementOf(task, now))
  const note = $derived(place.kind === 'day' ? place.carried : null)
</script>

<li data-task-id={task.id} draggable={drag ? 'true' : undefined} ondragstart={drag && ((event) => drag.start(event, task.id))} ondragend={drag?.end}>
  <TaskCard
    {task}
    groups={groupsOf(task, data.groups)}
    size="compact"
    selected={selected.has(task.id)}
    onselect={(event) => selectOnClick(task.id, event)}
    onopen={(card) => void openTask(task.id, card, undefined, task)}
    onedit={(card) => void editTask(task.id, card, undefined, task)}
    onmenu={(event, card) => openTaskMenu(event, card, task, listed())}
    touchSelects
    week={{ ...line, note }}
  />
</li>

<style>
  li {
    min-width: 0;
  }
</style>
