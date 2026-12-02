<script lang="ts">
  import { groupOptions } from '../lib/groups'
  import { data } from '../state/data.svelte'
  import { drafts, submission } from '../state/popover.svelte'
  import { submitMilestone } from '../state/submit.svelte'
  import FormProblems from './FormProblems.svelte'

  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    submitMilestone()
  }
</script>

<form {onsubmit}>
  <label>
    Name
    <input type="text" autocomplete="off" aria-required="true" bind:value={drafts.milestone.name} />
  </label>
  <label>
    Target date
    <input type="date" bind:value={drafts.milestone.targetDate} />
  </label>
  <label>
    Group (optional)
    <select bind:value={drafts.milestone.groupId}>
      <option value={null}>None</option>
      {#each groupOptions(data.groups) as { id, label } (id)}
        <option value={id}>{label}</option>
      {/each}
    </select>
  </label>
  <FormProblems problems={submission.milestone.problems} />
  <button type="submit" disabled={submission.milestone.busy}>Add milestone</button>
</form>
