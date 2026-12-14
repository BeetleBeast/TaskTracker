<script lang="ts">
  import { MIN_PASSWORD } from '../state/session.svelte'
  import { signUp } from './sign-up-state.svelte'

  let { onback }: { onback: () => void } = $props()

  let email = $state('')
  let username = $state('')
  let password = $state('')
  let error = $state('')
  let busy = $state(false)
  let sent = $state(false)

  async function submit(event: SubmitEvent) {
    event.preventDefault()
    busy = true
    error = ''
    const problem = await signUp({ email, username: username.trim(), password })
    busy = false
    if (problem) error = problem
    else sent = true
  }
</script>

<form onsubmit={submit}>
  <h1>Create account</h1>
  {#if sent}
    <p role="status">Waiting for approval. You can sign in once it is approved.</p>
  {:else}
    <label>
      Email
      <input type="email" autocomplete="email" required bind:value={email} />
    </label>
    <label>
      Username
      <input type="text" autocomplete="username" autocapitalize="off" spellcheck="false" required minlength="3" maxlength="30" bind:value={username} />
    </label>
    <label>
      Password
      <input type="password" autocomplete="new-password" required minlength={MIN_PASSWORD} bind:value={password} />
    </label>
    <button type="submit" disabled={busy}>Ask for access</button>
    {#if error}<p class="error" role="alert">{error}</p>{/if}
  {/if}
  <button type="button" class="link" onclick={onback}>Back to sign in</button>
</form>
