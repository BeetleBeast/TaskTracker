<script lang="ts">
  import { api, UnauthorizedError } from './api/client'
  import Login from './Login.svelte'

  type View = 'loading' | 'tasks' | 'login' | 'error'

  let view = $state<View>('loading')
  let count = $state(0)
  // Sign out is offered once we know accounts are on: the API answered 401 in this session,
  // or a returning user's cookie is still good (manage/info answers 200).
  let accountsOn = $state(false)
  let signOutError = $state('')

  async function checkSignedIn() {
    try {
      const response = await fetch('/api/account/manage/info', { credentials: 'same-origin' })
      if (response.ok) accountsOn = true
    } catch {
      // Not knowing only hides the button; the tasks still show.
    }
  }

  async function load() {
    view = 'loading'
    try {
      const { data } = await api.GET('/api/Tasks', { params: { query: { limit: 1 } } })
      count = data?.total ?? 0
      view = 'tasks'
      if (!accountsOn) await checkSignedIn()
    } catch (e) {
      if (e instanceof UnauthorizedError) {
        accountsOn = true
        view = 'login'
      } else view = 'error'
    }
  }

  async function signOut() {
    signOutError = ''
    try {
      const response = await fetch('/api/account/logout', { method: 'POST', credentials: 'same-origin' })
      if (!response.ok) {
        signOutError = 'Could not sign out. Try again.'
        return
      }
    } catch {
      signOutError = 'Could not sign out. Try again.'
      return
    }
    view = 'login'
  }

  load()
</script>

<main>
  {#if view === 'loading'}
    <p>Loading...</p>
  {:else if view === 'login'}
    <Login onsignedin={load} />
  {:else if view === 'error'}
    <p class="error" role="alert">Could not load tasks.</p>
  {:else}
    <h1>TaskTracker: {count} tasks</h1>
  {/if}
  {#if accountsOn && view !== 'login'}
    <button onclick={signOut}>Sign out</button>
    {#if signOutError}
      <p class="error" role="alert">{signOutError}</p>
    {/if}
  {/if}
</main>
