<script lang="ts">
  import { closePopover } from '../state/popover.svelte'
  import { moveTasks, statusNotice, waiting } from '../state/status-changes.svelte'

  let waitingOn = $state('')
  let followUpDate = $state('')

  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    const tasks = waiting.tasks
    closePopover()
    void moveTasks(tasks, 'Waiting', { waitingOn, followUpDate })
  }
</script>

<form {onsubmit}>
  <p>{waiting.tasks.length === 1 ? waiting.tasks[0].title : `${waiting.tasks.length} tasks`}</p>
  <label>
    Waiting on (optional)
    <input type="text" autocomplete="off" maxlength="200" bind:value={waitingOn} />
  </label>
  <label>
    Chase up on (optional)
    <input type="date" bind:value={followUpDate} />
  </label>
  <!-- While another change saves, this one would be lost with what was typed. -->
  <button type="submit" disabled={statusNotice.busy}>Move to Waiting</button>
</form>
