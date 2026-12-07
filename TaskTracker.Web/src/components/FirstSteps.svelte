<script lang="ts">
  import { countTasks } from '../api/tasks'
  import { data } from '../state/data.svelte'
  import { openPopover } from '../state/popover.svelte'

  // A start card for a new, empty database: what to do first, with buttons that do it. Shows only while
  // there is not a single task, done or not, and goes away by itself once the first one is added.

  let { where = 'page' }: { where?: 'page' | 'map' } = $props()

  let empty = $state(false)

  $effect(() => {
    void data.revision
    let current = true
    countTasks({})
      .then((n) => current && (empty = n === 0))
      .catch(() => current && (empty = false))
    return () => (current = false)
  })

  const hasGroups = $derived(data.groups.length > 0)
  const show = $derived(where === 'map' ? !hasGroups && !data.loading : empty)
</script>

{#if show}
  <section class={['first-steps', where]} aria-labelledby="first-steps-title">
    <h2 id="first-steps-title">{where === 'map' ? 'No groups on the map yet' : 'Nothing here yet'}</h2>
    <p>
      {where === 'map'
        ? 'Groups are the areas of the map. Tasks you put in a group appear inside it; a task can be in several.'
        : 'Groups hold tasks that belong together, such as Home or Work. Start with one, or add a task straight away.'}
    </p>
    <ol>
      <li class={{ done: hasGroups }}>
        {#if where === 'page'}<span class="step" aria-hidden="true">{hasGroups ? '✓' : '1'}</span>{/if}
        {#if hasGroups}
          <span>A group is there.</span>
        {:else}
          <button type="button" data-popover="group" aria-keyshortcuts={where === 'map' ? undefined : 'G'} onclick={(e) => openPopover('group', e.currentTarget)}>+ Add a group</button>
        {/if}
      </li>
      {#if where === 'page'}
        <li>
          <span class="step" aria-hidden="true">2</span>
          <button type="button" class="primary" aria-keyshortcuts="N" onclick={(e) => openPopover('task', e.currentTarget)}>+ Add your first task</button>
        </li>
      {/if}
    </ol>
  </section>
{/if}

<style>
  .first-steps {
    box-sizing: border-box;
    max-width: 30rem;
    padding: 1.25rem 1.5rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
  }

  .page {
    margin: 0 0 1.5rem;
  }

  /* In the middle of the empty map. */
  .map {
    position: absolute;
    top: 50%;
    left: 50%;
    width: min(30rem, 100% - 2rem);
    transform: translate(-50%, -50%);
  }

  h2 {
    margin: 0 0 0.375rem;
    font-size: 1.05rem;
  }

  p {
    margin: 0 0 1rem;
    color: var(--muted);
    font-size: 0.875rem;
  }

  ol {
    display: grid;
    gap: 0.5rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  li {
    display: flex;
    align-items: center;
    gap: 0.625rem;
  }

  .step {
    display: grid;
    flex: none;
    place-items: center;
    width: 1.5rem;
    height: 1.5rem;
    font-size: 0.75rem;
    font-weight: 600;
    color: var(--muted);
    border: 1px solid var(--border);
    border-radius: 50%;
  }

  .done {
    color: var(--muted);
  }

  .done .step {
    color: var(--bg);
    background: var(--accent);
    border-color: var(--accent);
  }
</style>
