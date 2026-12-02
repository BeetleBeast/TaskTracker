<script lang="ts">
  import { OPEN_STATUSES } from '../api/types'
  import { milestoneOptions } from '../lib/groups'
  import { STATUS_LABELS } from '../lib/status'
  import { data } from '../state/data.svelte'
  import { drafts, submission } from '../state/popover.svelte'
  import { submitTask } from '../state/submit.svelte'
  import FormProblems from './FormProblems.svelte'
  import GroupChecks from './GroupChecks.svelte'

  // Only read when the popover opens: typing must not open or close the disclosure.
  const startOpen = drafts.task.description !== '' || drafts.task.tags !== ''

  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    submitTask()
  }
</script>

<form {onsubmit}>
  <label>
    Title
    <input type="text" autocomplete="off" aria-required="true" bind:value={drafts.task.title} />
  </label>
  <label>
    Status
    <select bind:value={drafts.task.status}>
      {#each OPEN_STATUSES as status (status)}
        <option value={status}>{STATUS_LABELS[status]}</option>
      {/each}
    </select>
  </label>
  <label>
    Due date
    <input type="date" bind:value={drafts.task.dueDate} />
  </label>
  <label>
    Priority (1 to 10)
    <input type="text" inputmode="numeric" autocomplete="off" bind:value={drafts.task.priority} />
  </label>
  <GroupChecks bind:selected={drafts.task.groupIds} />
  <label>
    Milestone
    <select bind:value={drafts.task.milestoneId}>
      <option value={null}>None</option>
      {#each milestoneOptions(data.milestones, data.groups) as { id, label } (id)}
        <option value={id}>{label}</option>
      {/each}
    </select>
  </label>
  <details open={startOpen}>
    <summary>More</summary>
    <div class="fields">
      <label>
        Description
        <textarea rows="3" bind:value={drafts.task.description}></textarea>
      </label>
      <label>
        Tags (comma separated)
        <input type="text" autocomplete="off" bind:value={drafts.task.tags} />
      </label>
    </div>
  </details>
  <FormProblems problems={submission.task.problems} />
  <button type="submit" disabled={submission.task.busy}>Add task</button>
</form>
