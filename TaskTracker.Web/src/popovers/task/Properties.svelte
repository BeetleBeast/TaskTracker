<script lang="ts">
  import { t } from '../../i18n'
  import type { Task } from '../../api/types'
  import CalendarIcon from '../../components/CalendarIcon.svelte'
  import { eventsOf } from '../../lib/calendar'
  import { groupOptions, milestoneOptions } from '../../lib/groups'
  import { PRIORITY_BANDS, priorityLabel } from '../../lib/priority'
  import { offeredGroups, offeredMilestones } from '../../lib/sharing'
  import { ALL_STATUSES, STATUS_LABELS } from '../../lib/status'
  import { canMove } from '../../lib/status-moves'
  import type { TaskForm } from '../../lib/task-edit'
  import { data } from '../../state/data.svelte'
  import GroupChecks from '../GroupChecks.svelte'
  import CalendarChoices from './CalendarChoices.svelte'
  import Dropdown from './Dropdown.svelte'
  import MoreFields from './MoreFields.svelte'

  // The open task's properties, one column, each changed in place and saved with Save.

  let { task, form = $bindable() }: { task: Task; form: TaskForm } = $props()

  /** A Done task takes no changes but to its groups, milestone, assignee and blockers. */
  const locked = $derived(task.status === 'Done')
  const statuses = $derived(ALL_STATUSES.filter((s) => s === task.status || (s !== 'Done' && canMove(task.status, s))))
  /** Those it may be aimed at, and the one it is aimed at. */
  const milestones = $derived.by(() => {
    const offered = offeredMilestones(task, data.milestones, data.groups)
    return data.milestones.filter((m) => m.id === form.milestoneId || offered.includes(m))
  })
  const groupNames = $derived(
    groupOptions(data.groups)
      .filter((g) => form.groupIds.includes(g.id))
      .map((g) => g.label)
      .join(', '),
  )
</script>

<div class="props">
  <label class="prop">
    <span>{t.tasks.facts.status}</span>
    <select disabled={locked} bind:value={form.status}>
      {#each statuses as status (status)}
        <option value={status}>{STATUS_LABELS[status]}</option>
      {/each}
    </select>
  </label>
  {#if form.status === 'Waiting'}
    <label class="prop">
      <span>{t.tasks.facts.waitingOn}</span>
      <input type="text" autocomplete="off" maxlength="200" bind:value={form.waitingOn} />
    </label>
    <label class="prop">
      <span>{t.tasks.facts.chaseUp}</span>
      <input type="date" bind:value={form.followUpDate} />
    </label>
  {/if}
  <label class="prop">
    <span>{t.tasks.facts.due}</span>
    <input type="date" disabled={locked} bind:value={form.dueDate} />
  </label>
  <label class="prop">
    <span>{t.form.time}</span>
    <input type="time" disabled={locked || form.dueDate === ''} bind:value={form.dueTime} />
  </label>
  {#if eventsOf(task).length > 0}
    <div class="prop">
      <span></span>
      <Dropdown title={t.form.addToCalendarTitle}>
        {#snippet label()}<CalendarIcon /> {t.form.addToCalendar}{/snippet}
        {#snippet children(close)}<CalendarChoices {task} onchoose={close} />{/snippet}
      </Dropdown>
    </div>
  {/if}
  <label class="prop">
    <span>{t.tasks.facts.priority}</span>
    <select disabled={locked} bind:value={form.priority}>
      <option value="">{t.tasks.menu.none}</option>
      {#each PRIORITY_BANDS as { label, values } (label)}
        <optgroup {label}>
          {#each values as n (n)}<option value={String(n)}>{priorityLabel(n)}</option>{/each}
        </optgroup>
      {/each}
    </select>
  </label>
  <div class="prop">
    <span>{t.tasks.facts.groups}</span>
    <Dropdown class="value" title={t.form.changeGroups}>
      {#snippet label()}{groupNames || t.form.noGroup}{/snippet}
      {#snippet children()}<GroupChecks bind:selected={form.groupIds} offered={offeredGroups(task, data.groups)} />{/snippet}
    </Dropdown>
  </div>
  <label class="prop">
    <span>{t.tasks.facts.milestone}</span>
    <select bind:value={form.milestoneId}>
      <option value={null}>{task.hiddenMilestone ? t.tasks.facts.privateMilestone : t.form.noMilestone}</option>
      {#each milestoneOptions(milestones, data.groups) as { id, label } (id)}
        <option value={id}>{label}</option>
      {/each}
    </select>
  </label>
  <MoreFields bind:form {locked} selfId={task.id} {task} />
</div>

<style>
  .props {
    display: grid;
    gap: 0.375rem;
    align-content: start;
  }

  .props :global(.trigger.value) {
    width: 100%;
    overflow: hidden;
    padding: 0.25rem 0.4rem;
    font-size: 0.875rem;
    text-align: left;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .props :global(.dropdown) {
    min-width: 0;
  }
</style>
