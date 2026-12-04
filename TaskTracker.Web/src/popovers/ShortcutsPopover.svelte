<script lang="ts">
  import Keys from '../components/Keys.svelte'
  import { SHORTCUTS } from '../lib/shortcuts'
</script>

<div class="sections">
  {#each SHORTCUTS as { title, keys } (title)}
    <section>
      <h3>{title}</h3>
      <dl>
        {#each keys as { combo, what } (what)}
          <div class="row">
            <dt><Keys {combo} /></dt>
            <dd>{what}</dd>
          </div>
        {/each}
      </dl>
    </section>
  {/each}
  <p class="hint">Hover over a button to see its shortcut.</p>
</div>

<style>
  .sections {
    display: grid;
    gap: 1rem;
  }

  h3 {
    margin: 0 0 0.375rem;
    font-size: 0.75rem;
    font-weight: 600;
    letter-spacing: 0.04em;
    text-transform: uppercase;
    color: var(--muted);
  }

  dl {
    display: grid;
    gap: 0.3rem;
    margin: 0;
  }

  .row {
    display: grid;
    grid-template-columns: 11.5rem 1fr;
    align-items: baseline;
    gap: 0.75rem;
  }

  dd {
    margin: 0;
    font-size: 0.875rem;
  }

  .hint {
    margin: 0;
    font-size: 0.8125rem;
    color: var(--muted);
  }
</style>
