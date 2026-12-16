<script lang="ts">
  import { onMount } from 'svelte'
  import { t } from '../i18n'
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
      if (!handleApiError(e)) problems = [reasonOf(e) || t.account.usernameFailed]
    } finally {
      busy = false
    }
  }
</script>

{#if done}
  <p role="status">{t.account.usernameSaved(username.trim())}</p>
  <div class="form-footer">
    <span></span>
    <button type="button" class="primary" onclick={closePopover}>{t.common.close}</button>
  </div>
{:else}
  <form {onsubmit}>
    <label>
      {t.account.username}
      <input type="text" autocomplete="off" autocapitalize="off" spellcheck="false" required minlength="3" maxlength="30" bind:value={username} />
    </label>
    <FormProblems {problems} />
    <div class="form-footer">
      <span>{t.account.usernameHint}</span>
      <button type="submit" class="primary" disabled={busy}>{t.common.save}</button>
    </div>
  </form>
{/if}

<style>
  label {
    display: grid;
    gap: 0.25rem;
  }
</style>
