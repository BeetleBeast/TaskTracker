<script lang="ts">
  import { closePopover } from '../state/popover.svelte'
  import { changePassword, MIN_PASSWORD } from '../state/session.svelte'
  import FormProblems from './FormProblems.svelte'

  let current = $state('')
  let next = $state('')
  let again = $state('')
  let problems = $state<string[]>([])
  let busy = $state(false)
  let done = $state(false)

  async function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    if (next !== again) {
      problems = ['The two new passwords are not the same.']
      return
    }
    busy = true
    problems = []
    const problem = await changePassword(current, next)
    busy = false
    if (problem) problems = [problem]
    else done = true
  }
</script>

{#if done}
  <p role="status">Password changed. Other browsers and phones are signed out.</p>
  <div class="form-footer">
    <span></span>
    <button type="button" class="primary" onclick={closePopover}>Close</button>
  </div>
{:else}
  <form {onsubmit}>
    <label>
      Current password
      <input type="password" autocomplete="current-password" required bind:value={current} />
    </label>
    <label>
      New password
      <input type="password" autocomplete="new-password" required minlength={MIN_PASSWORD} bind:value={next} />
    </label>
    <label>
      New password again
      <input type="password" autocomplete="new-password" required bind:value={again} />
    </label>
    <FormProblems {problems} />
    <div class="form-footer">
      <span>At least {MIN_PASSWORD} characters.</span>
      <button type="submit" class="primary" disabled={busy}>Change password</button>
    </div>
  </form>
{/if}

<style>
  label {
    display: grid;
    gap: 0.25rem;
  }
</style>
