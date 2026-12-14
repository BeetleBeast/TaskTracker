<script lang="ts">
  import type { Task } from '../../api/types'
  import { LOCATION_MAX, mapLink } from '../../lib/location'
  import { reminderDtos, reminderLabel, validateReminders } from '../../lib/reminders'
  import { anchorIn, repeatSummary } from '../../lib/repeat'
  import { newTask, sameOwner } from '../../lib/sharing'
  import type { TaskForm } from '../../lib/task-edit'
  import { data } from '../../state/data.svelte'
  import BlockedByField from './BlockedByField.svelte'
  import Dropdown from './Dropdown.svelte'
  import RemindersField from './RemindersField.svelte'
  import RepeatField from './RepeatField.svelte'

  // The fields beyond the basics, as rows of a property list. On a Done task only who did it and
  // what it waited on can change.

  let {
    form = $bindable(),
    locked = false,
    selfId = null,
    task,
  }: { form: TaskForm; locked?: boolean; selfId?: number | null; task?: Task } = $props()

  const map = $derived(mapLink(form.location, form.coordinates))
  const allGroups = $derived([...data.groups, ...data.archivedGroups])
  /** For a task being made, whose it will be follows from the chosen groups. */
  const placed = $derived(task ?? newTask(form.groupIds, allGroups))

  const reminderSummary = $derived.by(() => {
    const rows = form.reminders
    if (rows.length === 0) return 'None'
    if (validateReminders(rows).length > 0) return 'Check the reminders'
    return rows.length === 1 ? reminderLabel(reminderDtos(rows)[0]) : `${rows.length} reminders`
  })

  const repeats = $derived(repeatSummary(form.repeat, anchorIn(form.dueDate, form.scheduledDate, form.repeat.dates), form.repeatFrom))
</script>

<label class="prop">
  <span>Scheduled</span>
  <input type="date" disabled={locked} bind:value={form.scheduledDate} />
</label>
<div class="prop">
  <span>Repeat</span>
  <Dropdown class="value" name="Repeat: {repeats}" title={repeats} disabled={locked}>
    {#snippet label()}{repeats}{/snippet}
    {#snippet children()}<RepeatField bind:form />{/snippet}
  </Dropdown>
</div>
<div class="prop">
  <span>Reminders</span>
  <Dropdown class="value" title="Change the reminders" disabled={locked}>
    {#snippet label()}{reminderSummary}{/snippet}
    {#snippet children()}<RemindersField bind:rows={form.reminders} disabled={locked} />{/snippet}
  </Dropdown>
</div>
<label class="prop">
  <span>Tags</span>
  <input type="text" autocomplete="off" placeholder="home, errand" disabled={locked} bind:value={form.tags} />
</label>
<label class="prop">
  <span>Assignee</span>
  <input type="text" autocomplete="off" maxlength="100" placeholder="Who it is for" bind:value={form.assignee} />
</label>
<div class="prop">
  <span>Progress</span>
  <div class="progress">
    <input type="text" inputmode="decimal" aria-label="Progress so far" placeholder="0" disabled={locked} bind:value={form.progress} />
    <span>of</span>
    <input type="text" inputmode="decimal" aria-label="Target" placeholder="target" disabled={locked} bind:value={form.progressTarget} />
    <input type="text" autocomplete="off" maxlength="20" aria-label="Unit" placeholder="unit" disabled={locked} bind:value={form.progressUnit} />
  </div>
</div>
<label class="prop">
  <span>Place</span>
  <input type="text" autocomplete="off" maxlength={LOCATION_MAX} placeholder="Name or address" disabled={locked} bind:value={form.location} />
</label>
<label class="prop" title="In Google Maps, right-click the spot and click the numbers to copy them">
  <span>Coordinates</span>
  <input type="text" autocomplete="off" spellcheck="false" placeholder="lat, lng (optional)" disabled={locked} bind:value={form.coordinates} />
</label>
{#if map}
  <div class="prop">
    <span></span>
    <a class="map" href={map} target="_blank" rel="noopener noreferrer">Open in Maps <span aria-hidden="true">↗</span></a>
  </div>
{/if}
<div class="prop">
  <span>Blocked by</span>
  <BlockedByField
    bind:ids={form.blockedBy}
    {selfId}
    hidden={Number(task?.hiddenBlockers ?? 0)}
    offer={(other) => sameOwner(placed, other, allGroups)}
  />
</div>

<style>
  :global(.prop .trigger.value) {
    width: 100%;
    overflow: hidden;
    padding: 0.25rem 0.4rem;
    font-size: 0.875rem;
    text-align: left;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  :global(.prop .dropdown) {
    min-width: 0;
  }

  .progress {
    display: grid;
    grid-template-columns: 1fr auto 1fr 1.2fr;
    align-items: center;
    gap: 0.25rem;
    min-width: 0;
  }

  .progress input {
    min-width: 0;
    width: 100%;
  }

  .progress span {
    color: var(--muted);
  }

  .map {
    padding: 0 0.4rem;
    color: var(--accent);
  }
</style>
