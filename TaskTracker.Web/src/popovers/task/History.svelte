<script lang="ts">
  import { t } from '../../i18n'
  import { formatDateTime } from '../../i18n/format'
  import type { Task } from '../../api/types'
  import { extras } from '../../state/task-extras.svelte'

  let { task }: { task: Task } = $props()

  const day = (value: string) =>
    formatDateTime(new Date(value), { day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' })
  const log = $derived(extras.of === task.id ? extras.completions : [])
</script>

<dl>
  <dt>{t.form.created}</dt>
  <dd>{day(task.createdAt)}</dd>
  {#if task.updatedAt}
    <dt>{t.form.lastChanged}</dt>
    <dd>{day(task.updatedAt)}</dd>
  {/if}
  {#if task.completedAt}
    <dt>{t.form.completed}</dt>
    <dd>{day(task.completedAt)}{task.completionCount > 1 ? t.form.timesInAll(task.completionCount) : ''}</dd>
  {/if}
</dl>
{#if log.length > 0}
  <ul>
    {#each log as entry (entry.id)}
      <li>
        <span>{entry.skipped ? t.form.skippedOn(day(entry.completedAt)) : t.form.completedOn(day(entry.completedAt))}</span>
        {#if entry.note}<p>{entry.note}</p>{/if}
      </li>
    {/each}
  </ul>
{/if}

<style>
  dl {
    display: grid;
    grid-template-columns: auto 1fr;
    gap: 0.125rem 0.75rem;
    margin: 0;
    font-size: 0.875rem;
  }

  dt {
    color: var(--muted);
  }

  dd {
    margin: 0;
  }

  ul {
    margin: 0.75rem 0 0;
    padding-left: 1.125rem;
    font-size: 0.875rem;
  }

  p {
    margin: 0;
    color: var(--muted);
  }
</style>
