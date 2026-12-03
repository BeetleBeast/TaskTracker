<script lang="ts">
  import { onDestroy } from 'svelte'
  import GroupMark from '../../components/GroupMark.svelte'
  import { groupOptions } from '../../lib/groups'
  import { data } from '../../state/data.svelte'
  import { ui } from '../../state/ui.svelte'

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
</script>

<section aria-label="Group key">
  {#if data.groups.length === 0}
    <p>{data.loading ? 'Loading…' : 'No groups yet.'}</p>
  {:else}
    <ul>
      {#each groupOptions(data.groups) as { id, label } (id)}
        <li>
          <button
            type="button"
            class={{ target: dropTarget === id }}
            data-group-id={id}
            title="Show {label} on the map"
            onclick={() => onpick(id)}
            onpointerenter={() => highlight(id)}
            onpointerleave={() => highlight(null)}
            onfocus={() => highlight(id)}
            onblur={() => highlight(null)}
          >
            <!-- The name is written next to the mark, so screen readers need it only once. -->
            <span class="mark" aria-hidden="true"><GroupMark groups={[groupsById.get(id)!]} /></span>
            <span class="name">{label}</span>
          </button>
        </li>
      {/each}
    </ul>
  {/if}
</section>

<style>
  /* Scrolls when the map gives it less room than the list needs. */
  section {
    overflow: auto;
    padding: 0.25rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
  }

  ul {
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

  p {
    margin: 0;
    padding: 0.2rem 0.4rem;
    font-size: 0.8125rem;
    color: var(--muted);
  }
</style>
