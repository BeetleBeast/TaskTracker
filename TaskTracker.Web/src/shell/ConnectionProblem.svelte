<script lang="ts">
  import { t } from '../i18n'
  import { formatDate, formatTime } from '../i18n/format'
  import { diagnose } from '../lib/health'
  import { bump, loadReference } from '../state/data.svelte'
  import { health } from '../state/health.svelte'

  // Says what is out of reach and what to check, or that what is shown was kept from before. It goes away
  // with the first request that works.

  /** Off on the sign-in screen, where signing in is the thing to try again. */
  let { retry = true }: { retry?: boolean } = $props()

  const text = t.shell.connection
  let retrying = $state(false)

  const away = $derived(health.cachedAt !== null || health.problem === 'server')
  const readAt = $derived(
    health.cachedAt === null
      ? ''
      : text.readAt(
          formatDate(new Date(health.cachedAt), { day: 'numeric', month: 'short' }),
          formatTime(new Date(health.cachedAt), { hour: '2-digit', minute: '2-digit' }),
        ),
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

<!-- A sentence with its `code` parts shown as code. -->
{#snippet rich(sentence: string)}
  {#each sentence.split('`') as part, i (i)}{#if i % 2}<code>{part}</code>{:else}{part}{/if}{/each}
{/snippet}

{#if health.cachedAt !== null && health.problem !== 'database'}
  <section class="connection kept" role="alert">
    <h2>{text.cantReach}</h2>
    <p>{text.kept(readAt)}</p>
    {#if retry}
      <button type="button" disabled={retrying} onclick={tryAgain}>{retrying ? text.trying : text.tryAgain}</button>
    {/if}
  </section>
{:else if health.problem}
  <section class="connection" role="alert">
    {#if health.problem === 'database'}
      <h2>{text.noDatabase}</h2>
      <p>{text.onComputer}</p>
      <ul>
        <li>{text.sqlRunning}</li>
        <li>{@render rich(text.connectionString)}</li>
        <li>{@render rich(text.databaseExists)}</li>
      </ul>
      <p>{@render rich(text.restart)}</p>
    {:else}
      <h2>{text.cantReach}</h2>
      <p>{text.checkThat}</p>
      <ul>
        <li>{@render rich(text.apiRunning)}</li>
        <li>{@render rich(text.listens)}</li>
        <li>{text.otherDevice}</li>
      </ul>
    {/if}
    {#if retry}
      <button type="button" disabled={retrying} onclick={tryAgain}>{retrying ? text.trying : text.tryAgain}</button>
    {/if}
  </section>
{:else if health.checking}
  <p class="checking" role="status">{text.checking}</p>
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
