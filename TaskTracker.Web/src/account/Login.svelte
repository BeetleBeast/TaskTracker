<script lang="ts">
  let { onsignedin }: { onsignedin: (email: string) => void } = $props()

  let email = $state('')
  let password = $state('')
  let error = $state('')
  let busy = $state(false)

  async function submit(event: SubmitEvent) {
    event.preventDefault()
    busy = true
    error = ''
    try {
      // Plain fetch: the api client turns every 401 into UnauthorizedError.
      const response = await fetch('/api/account/login?useCookies=true', {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email, password }),
      })
      if (response.ok) onsignedin(email)
      else if (response.status === 401) error = 'Wrong email or password, or the account is locked for a few minutes.'
      else if (response.status === 429) error = 'Too many attempts, try again in a minute.'
      else error = `Sign-in failed (${response.status}).`
    } catch {
      error = 'Could not reach the server.'
    } finally {
      busy = false
    }
  }
</script>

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
</form>
