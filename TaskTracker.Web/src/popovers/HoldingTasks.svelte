<script lang="ts">
  import { t } from '../i18n'
  import type { Task } from '../api/types'
  import { STATUS_LABELS } from '../lib/status'
  import { popover } from '../state/popover.svelte'
  import { openTask } from '../state/task-popover.svelte'

  // The tasks that hold a group or milestone in place, each opening in the task window.

  let { tasks, total }: { tasks: Task[]; total: number } = $props()
</script>

<ul class="holding">
  {#each tasks as task (task.id)}
    <li>
      <button type="button" onclick={() => void openTask(task.id, popover.opener, undefined, task)}>
        <span>{task.title}</span> <span>{STATUS_LABELS[task.status]}</span>
      </button>
    </li>
  {/each}
</ul>
{#if tasks.length > 0 && total > tasks.length}
  <p class="note">{t.manage.showingOf(tasks.length, total)}</p>
{/if}
