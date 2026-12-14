<script lang="ts">
  import { onMount } from 'svelte'
  import { isPhone } from '../phone/config'
  import { requestFailed, requestWorked } from '../state/health.svelte'
  import { signIn } from './auth'
  import SignUp from './SignUp.svelte'
  import { checkSignUp, signup } from './sign-up-state.svelte'

  let { onsignedin }: { onsignedin: (email: string) => void } = $props()

  let email = $state('')
  let password = $state('')
  let error = $state('')
  let busy = $state(false)
  let creating = $state(false)

  onMount(() => {
    if (!isPhone) void checkSignUp()
  })

  async function submit(event: SubmitEvent) {
    event.preventDefault()
    busy = true
    error = ''
    const result = await signIn(email, password)
    busy = false
    // Not through the api client, so this says how it went itself: 200, 401 and 403 all took a working database.
    if (result.ok || result.status === 401 || result.status === 403) requestWorked()
    else if (result.status === null || result.status >= 500) void requestFailed()

    if (result.ok) onsignedin(email)
    else if (result.status === null) error = 'Could not reach the server.'
    else if (result.status === 403) error = 'Waiting for approval.'
    else if (result.status === 401) error = 'Wrong email or password, or the account is locked for a few minutes.'
    else if (result.status === 429) error = 'Too many attempts, try again in a minute.'
    else error = `Sign-in failed (${result.status}).`
  }
</script>

{#if creating}
  <SignUp onback={() => (creating = false)} />
{:else}
  <form onsubmit={submit}>
    <h1>Sign in</h1>
    <label>
      Email
      <input type="email" autocomplete="username" required bind:value={email} />
    </label>
    <label>
      Password
      <input type="password" autocomplete="current-password" required bind:value={password} />
    </label>
    <button type="submit" disabled={busy}>Sign in</button>
    {#if error}<p class="error" role="alert">{error}</p>{/if}
    {#if signup.open && !isPhone}
      <button type="button" class="link" onclick={() => (creating = true)}>Create an account</button>
    {/if}
  </form>
{/if}
