<script lang="ts">
  import Keys from '../components/Keys.svelte'
  import { t } from '../i18n'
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
  <p class="hint">{t.shell.hoverHint}</p>
</div>

<style>
  /* Two columns where there is room. */
  .sections {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(min(24rem, 100%), 1fr));
    align-items: start;
    gap: 1.25rem 2rem;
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
    grid-template-columns: 9.5rem 1fr;
    align-items: baseline;
    gap: 0.75rem;
  }

  dd {
    margin: 0;
    font-size: 0.875rem;
  }

  .hint {
    grid-column: 1 / -1;
    margin: 0;
    font-size: 0.8125rem;
    color: var(--muted);
  }
</style>
