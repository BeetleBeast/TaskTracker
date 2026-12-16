<script lang="ts">
  import { t } from '../../i18n'
  import { emptyReminder, MAX_REMINDERS, type ReminderRow } from '../../lib/reminders'
  import { alerts } from '../../state/alerts.svelte'

  let { rows = $bindable(), disabled = false }: { rows: ReminderRow[]; disabled?: boolean } = $props()
</script>

<div class="reminders">
  {#each rows as row, i (i)}
    <div class="row">
      <input type="text" inputmode="numeric" aria-label={t.form.howLong} class="amount" {disabled} bind:value={row.amount} />
      <select aria-label={t.form.unit} {disabled} bind:value={row.unit}>
        <option value="minutes">{t.form.reminderUnits.minutes}</option>
        <option value="hours">{t.form.reminderUnits.hours}</option>
        <option value="days">{t.form.reminderUnits.days}</option>
      </select>
      <select aria-label={t.form.beforeWhich} {disabled} bind:value={row.of}>
        <option value="Due">{t.form.beforeDue}</option>
        <option value="Scheduled">{t.form.beforeScheduled}</option>
      </select>
      <button type="button" class="remove" aria-label={t.form.removeReminder} {disabled} onclick={() => (rows = rows.filter((_, j) => j !== i))}>×</button>
    </div>
  {/each}
  {#if !disabled && rows.length < MAX_REMINDERS}
    <button type="button" class="link" onclick={() => (rows = [...rows, emptyReminder()])}>{t.form.addReminder}</button>
  {/if}
  {#if rows.length > 0}
    <small>
      {alerts.on && alerts.permission === 'granted'
        ? t.form.alertsOn
        : t.form.alertsOff}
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
