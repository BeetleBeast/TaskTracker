<script lang="ts">
  import { emptyReminder, MAX_REMINDERS, type ReminderRow } from '../../lib/reminders'
  import { alerts } from '../../state/alerts.svelte'

  let { rows = $bindable(), disabled = false }: { rows: ReminderRow[]; disabled?: boolean } = $props()
</script>

<div class="reminders">
  {#each rows as row, i (i)}
    <div class="row">
      <input type="text" inputmode="numeric" aria-label="How long before" class="amount" {disabled} bind:value={row.amount} />
      <select aria-label="Unit" {disabled} bind:value={row.unit}>
        <option value="minutes">min</option>
        <option value="hours">hours</option>
        <option value="days">days</option>
      </select>
      <select aria-label="Before which date" {disabled} bind:value={row.of}>
        <option value="Due">before due</option>
        <option value="Scheduled">before scheduled</option>
      </select>
      <button type="button" class="remove" aria-label="Remove this reminder" {disabled} onclick={() => (rows = rows.filter((_, j) => j !== i))}>×</button>
    </div>
  {/each}
  {#if !disabled && rows.length < MAX_REMINDERS}
    <button type="button" class="link" onclick={() => (rows = [...rows, emptyReminder()])}>+ Add reminder</button>
  {/if}
  {#if rows.length > 0}
    <small>
      {alerts.on && alerts.permission === 'granted'
        ? 'Alerts show while the app is open.'
        : 'For alerts, switch them on with the bell in the top bar.'}
    </small>
  {/if}
</div>

<style>
  .reminders {
    display: grid;
    gap: 0.25rem;
    min-width: 0;
  }

  .row {
    display: flex;
    gap: 0.25rem;
    min-width: 0;
  }

  .row select {
    flex: 1;
    min-width: 0;
    padding-inline: 0.25rem;
  }

  .amount {
    width: 3rem;
    flex: none;
  }

  .remove {
    padding: 0 0.35rem;
    background: transparent;
    border: 0;
  }

  small {
    color: var(--muted);
  }
</style>
