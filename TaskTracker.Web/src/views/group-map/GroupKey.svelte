<script lang="ts">
  import { t } from '../../i18n'
  import { onDestroy } from 'svelte'
  import GroupMark from '../../components/GroupMark.svelte'
  import { groupOptions } from '../../lib/groups'
  import { data } from '../../state/data.svelte'
  import { map } from '../../state/map.svelte'
  import { setKeyOpen, ui } from '../../state/ui.svelte'

  let {
    onpick,
    dropTarget = null,
  }: {
    onpick: (id: number) => void
    /** The entry a drag is over. Cards are dropped on it by the map, which finds it by data-group-id. */
    dropTarget?: number | null
  } = $props()

  const groupsById = $derived(new Map(data.groups.map((g) => [g.id, g])))

  const highlight = (id: number | null) => (ui.highlightGroupId = id)

  // A hidden key gets no pointerleave, and the cards of every view would stay dimmed.
  onDestroy(() => highlight(null))

  function toggle() {
    setKeyOpen(!ui.keyOpen)
    highlight(null)
  }
</script>

<!-- Folded, the Legend keeps its corner as a small pill, so it opens where it closed. -->
<section aria-label={t.views.legend} class={{ folded: !ui.keyOpen }}>
  <button type="button" class="head" aria-expanded={ui.keyOpen} aria-controls="legend-entries" title={ui.keyOpen ? t.views.hideLegend : t.views.showLegend} onclick={toggle}>
    <span>{t.views.legend}</span>
    <svg class="chevron" viewBox="0 0 12 12" width="12" height="12" aria-hidden="true"><path d="M3 7.5 6 4.5l3 3" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" /></svg>
  </button>
  {#if !ui.keyOpen}
    <!-- Only the head shows. -->
  {:else if data.groups.length === 0}
    <p>{data.loading ? t.form.loading : t.manage.noGroupsYet}</p>
  {:else}
    <ul id="legend-entries">
      {#each groupOptions(data.groups) as { id, label } (id)}
        {@const stats = map.stats.get(id)}
        <li>
          <button
            type="button"
            class={{ target: dropTarget === id }}
            data-group-id={id}
            title={t.views.showOnMap(label)}
            onclick={() => onpick(id)}
            onpointerenter={() => highlight(id)}
            onpointerleave={() => highlight(null)}
            onfocus={() => highlight(id)}
            onblur={() => highlight(null)}
          >
            <!-- The name is written next to the mark, so screen readers need it only once. -->
            <span class="mark" aria-hidden="true"><GroupMark groups={[groupsById.get(id)!]} /></span>
            <span class="name">{label}</span>
            {#if stats}
              <span class="counts">
                <span title={t.views.openTasks}>{stats.open}<span class="sr-only"> {t.views.openWord}</span></span>
                {#if stats.overdue > 0}
                  <span class="overdue" title={t.views.overdueTasks}><span aria-hidden="true">!</span>{stats.overdue}<span class="sr-only"> {t.views.overdueWord}</span></span>
                {/if}
              </span>
            {/if}
          </button>
        </li>
      {/each}
    </ul>
  {/if}
</section>

<style>
  /* Scrolls when the map gives it less room than the list needs. */
  section {
    display: flex;
    flex-direction: column;
    min-height: 0;
    padding: 0.25rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
  }

  section.folded {
    align-self: flex-start;
    padding: 0;
    border-radius: 999px;
  }

  .head {
    justify-content: space-between;
    gap: 0.75rem;
    padding: 0.2rem 0.4rem 0.3rem;
    font-size: 0.75rem;
    font-weight: 600;
    letter-spacing: 0.04em;
    text-transform: uppercase;
    color: var(--muted);
  }

  .head:hover {
    color: var(--fg);
  }

  .folded .head {
    padding: 0.3rem 0.7rem;
    border-radius: 999px;
  }

  .chevron {
    flex: none;
    transition: rotate 120ms ease;
  }

  .folded .chevron {
    rotate: 180deg;
  }

  ul {
    overflow: auto;
    min-height: 0;
    display: grid;
    /* An automatic track would grow to the width of the longest name. */
    grid-template-columns: minmax(0, 1fr);
    gap: 0.125rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  button {
    display: flex;
    align-items: center;
    gap: 0.375rem;
    width: 100%;
    padding: 0.2rem 0.4rem;
    font-size: 0.8125rem;
    text-align: left;
    background: transparent;
    border-color: transparent;
  }

  button:hover {
    border-color: var(--border);
    background: var(--bg);
  }

  button.target {
    background: var(--bg);
    border: 1px dashed var(--fg);
  }

  .mark {
    display: flex;
    flex: none;
  }

  .name {
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  /* Pushed to the right, in line across the entries. */
  .counts {
    display: flex;
    flex: none;
    gap: 0.375rem;
    margin-left: auto;
    padding-left: 0.5rem;
    font-size: 0.75rem;
    font-variant-numeric: tabular-nums;
    color: var(--muted);
  }

  .overdue {
    font-weight: 600;
    color: var(--overdue);
  }

  p {
    margin: 0;
    padding: 0.2rem 0.4rem;
    font-size: 0.8125rem;
    color: var(--muted);
  }
</style>
