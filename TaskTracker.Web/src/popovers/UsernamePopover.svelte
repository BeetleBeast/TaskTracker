<script lang="ts">
  import { onMount } from 'svelte'
  import { getUsername, setUsername } from '../api/groups'
  import { reasonOf } from '../api/unwrap'
  import { closePopover } from '../state/popover.svelte'
  import { handleApiError } from '../state/session.svelte'
  import FormProblems from './FormProblems.svelte'

  let username = $state('')
  let problems = $state<string[]>([])
  let busy = $state(false)
  let done = $state(false)

  onMount(() => {
    getUsername()
      .then((current) => (username ||= current ?? ''))
      .catch((e) => handleApiError(e) || console.warn('Could not load the username.', e))
  })

  async function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    busy = true
    problems = []
    try {
      await setUsername(username.trim())
      done = true
    } catch (e) {
      if (!handleApiError(e)) problems = [reasonOf(e) || 'Could not save the username.']
    } finally {
      busy = false
    }
  }
</script>

{#if done}
  <p role="status">Saved. Others can add you as “{username.trim()}”.</p>
  <div class="form-footer">
    <span></span>
    <button type="button" class="primary" onclick={closePopover}>Close</button>
  </div>
{:else}
  <form {onsubmit}>
    <label>
      Username
      <input type="text" autocomplete="off" autocapitalize="off" spellcheck="false" required minlength="3" maxlength="30" bind:value={username} />
    </label>
    <FormProblems {problems} />
    <div class="form-footer">
      <span>What others see; you still sign in with your email.</span>
      <button type="submit" class="primary" disabled={busy}>Save</button>
    </div>
  </form>
{/if}

<style>
  label {
    display: grid;
    gap: 0.25rem;
  }
</style>
