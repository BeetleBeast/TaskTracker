<script lang="ts">
  import { diagnose } from '../lib/health'
  import { bump, loadReference } from '../state/data.svelte'
  import { health } from '../state/health.svelte'

  // Says what is out of reach and what to check, or that what is shown was kept from before. It goes away
  // with the first request that works.

  /** Off on the sign-in screen, where signing in is the thing to try again. */
  let { retry = true }: { retry?: boolean } = $props()

  let retrying = $state(false)

  const away = $derived(health.cachedAt !== null || health.problem === 'server')
  const readAt = $derived(
    health.cachedAt === null
      ? ''
      : `${new Date(health.cachedAt).toLocaleDateString('en-GB', { day: 'numeric', month: 'short' })} at ${new Date(health.cachedAt).toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' })}`,
  )

  // Looks for the server again by itself, so that a phone coming back home needs no button.
  $effect(() => {
    if (!away || !retry) return
    const look = async () => {
      if (!retrying && (await diagnose(fetch, 10_000)) === null) await tryAgain()
    }
    const timer = setInterval(look, 30_000)
    window.addEventListener('online', look)
    return () => {
      clearInterval(timer)
      window.removeEventListener('online', look)
    }
  })

  async function tryAgain() {
    retrying = true
    // The views reload what they show.
    bump()
    try {
      await loadReference()
    } catch (e) {
      console.warn('Still could not load groups and milestones.', e)
    } finally {
      retrying = false
    }
  }
</script>

{#if health.cachedAt !== null && health.problem !== 'database'}
  <section class="connection kept" role="alert">
    <h2>Can’t reach the TaskTracker server</h2>
    <p>
      Showing what was loaded on {readAt}, so it may be out of date. You can look, but changes can’t be saved until the
      server is back. Only what you had opened before is here.
    </p>
    {#if retry}
      <button type="button" disabled={retrying} onclick={tryAgain}>{retrying ? 'Trying…' : 'Try again'}</button>
    {/if}
  </section>
{:else if health.problem}
  <section class="connection" role="alert">
    {#if health.problem === 'database'}
      <h2>TaskTracker can’t reach its database</h2>
      <p>On the computer that runs the API, check that:</p>
      <ul>
        <li>SQL Server is running. In Windows Services it is “SQL Server (SQLEXPRESS)” or “SQL Server (MSSQLSERVER)”.</li>
        <li>
          The connection string <code>ConnectionStrings:TaskTracker</code> names the right server. SQL Server Express is
          usually <code>.\SQLEXPRESS</code>, not <code>.</code> (a single dot).
        </li>
        <li>The database exists. A new machine needs <code>schema.sql</code> run once.</li>
      </ul>
      <p>
        Restart the API after changing the connection string. After starting SQL Server, the API can take up to a minute
        to notice. The steps are in <code>README.md</code> under “Setting up another machine”.
      </p>
    {:else}
      <h2>Can’t reach the TaskTracker server</h2>
      <p>Check that:</p>
      <ul>
        <li>The API is running (<code>dotnet run --project TaskTracker.Api</code>), and what its window says.</li>
        <li>While developing, it listens on <code>http://localhost:5167</code>.</li>
        <li>On a phone or another computer: this device can reach that computer (the same network, or a VPN).</li>
      </ul>
    {/if}
    {#if retry}
      <button type="button" disabled={retrying} onclick={tryAgain}>{retrying ? 'Trying…' : 'Try again'}</button>
    {/if}
  </section>
{:else if health.checking}
  <p class="checking" role="status">Something failed. Checking the server and the database…</p>
{/if}

<style>
  .connection {
    box-sizing: border-box;
    max-width: 44rem;
    margin: 0 0 1rem;
    padding: 0.875rem 1.25rem;
    background: var(--surface);
    border: 1px solid var(--error);
    border-radius: 0.6rem;
  }

  /* On the sign-in screen, centred over the form. */
  :global(#app) > .connection {
    width: min(44rem, 100% - 2rem);
    margin: 1rem auto 0;
  }

  /* The Map has no padding of its own. */
  :global(main:has(> .group-map)) > .connection,
  :global(main:has(> .group-map)) > .checking {
    margin: 0.75rem;
  }

  /* Not an error to fix here: a state to be aware of. */
  .kept {
    border-color: var(--priority-high);
  }

  .kept h2 {
    color: var(--priority-high);
  }

  h2 {
    margin: 0 0 0.375rem;
    font-size: 1.05rem;
    color: var(--error);
  }

  p {
    margin: 0.375rem 0;
  }

  ul {
    margin: 0.375rem 0;
    padding-left: 1.25rem;
  }

  code {
    overflow-wrap: anywhere;
  }

  button {
    margin-top: 0.375rem;
  }

  .checking {
    margin: 0 0 0.5rem;
    color: var(--muted);
  }
</style>
