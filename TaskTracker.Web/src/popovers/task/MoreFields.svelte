<script lang="ts">
  import { LOCATION_MAX, mapLink } from '../../lib/location'
  import { reminderDtos, reminderLabel, validateReminders } from '../../lib/reminders'
  import { REPEAT_CHOICES } from '../../lib/repeat'
  import type { TaskForm } from '../../lib/task-edit'
  import BlockedByField from './BlockedByField.svelte'
  import Dropdown from './Dropdown.svelte'
  import RemindersField from './RemindersField.svelte'

  // The fields beyond the basics, as rows of a property list. On a Done task only who did it and
  // what it waited on can change.

  let {
    form = $bindable(),
    locked = false,
    selfId = null,
  }: { form: TaskForm; locked?: boolean; selfId?: number | null } = $props()

  const map = $derived(mapLink(form.location, form.coordinates))

  const reminderSummary = $derived.by(() => {
    const rows = form.reminders
    if (rows.length === 0) return 'None'
    if (validateReminders(rows).length > 0) return 'Check the reminders'
    return rows.length === 1 ? reminderLabel(reminderDtos(rows)[0]) : `${rows.length} reminders`
  })

  const REPEAT_LABELS: Record<(typeof REPEAT_CHOICES)[number], string> = {
    Never: 'Never',
    Daily: 'Every day',
    Weekly: 'Every week',
    Monthly: 'Every month',
    Yearly: 'Every year',
    Custom: 'Custom rule…',
  }
</script>

<label class="prop">
  <span>Scheduled</span>
  <input type="date" disabled={locked} bind:value={form.scheduledDate} />
</label>
<div class="prop">
  <label for="repeat-{selfId ?? 'new'}">Repeat</label>
  <div class="stack">
    <select id="repeat-{selfId ?? 'new'}" disabled={locked} bind:value={form.repeat}>
      {#each REPEAT_CHOICES as choice (choice)}
        <option value={choice}>{REPEAT_LABELS[choice]}</option>
      {/each}
    </select>
    {#if form.repeat === 'Custom'}
      <input type="text" autocomplete="off" spellcheck="false" placeholder="FREQ=WEEKLY;BYDAY=MO" aria-label="Repeat rule" disabled={locked} bind:value={form.customRule} />
    {/if}
  </div>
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
  <BlockedByField bind:ids={form.blockedBy} {selfId} />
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

  .stack {
    display: grid;
    gap: 0.25rem;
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
