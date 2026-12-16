<script lang="ts">
  import { t } from '../i18n'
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
      problems = [t.account.passwordsDiffer]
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
  <p role="status">{t.account.passwordChanged}</p>
  <div class="form-footer">
    <span></span>
    <button type="button" class="primary" onclick={closePopover}>{t.common.close}</button>
  </div>
{:else}
  <form {onsubmit}>
    <label>
      {t.account.currentPassword}
      <input type="password" autocomplete="current-password" required bind:value={current} />
    </label>
    <label>
      {t.account.newPassword}
      <input type="password" autocomplete="new-password" required minlength={MIN_PASSWORD} bind:value={next} />
    </label>
    <label>
      {t.account.newPasswordAgain}
      <input type="password" autocomplete="new-password" required bind:value={again} />
    </label>
    <FormProblems {problems} />
    <div class="form-footer">
      <span>{t.account.atLeast(MIN_PASSWORD)}</span>
      <button type="submit" class="primary" disabled={busy}>{t.account.changePassword}</button>
    </div>
  </form>
{/if}

<style>
  label {
    display: grid;
    gap: 0.25rem;
  }
</style>
