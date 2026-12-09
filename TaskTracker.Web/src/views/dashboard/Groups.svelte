<script lang="ts">
  import GroupMark from '../../components/GroupMark.svelte'
  import { isFilterActive } from '../../lib/filter'
  import { groupOptions } from '../../lib/groups'
  import { data } from '../../state/data.svelte'
  import { filter } from '../../state/filter.svelte'
  import { openGroup } from '../../state/manage.svelte'

  let { taskCounts }: { taskCounts: ReadonlyMap<number, number> | null } = $props()

  const allGroups = $derived([...data.groups, ...data.archivedGroups])
  const groupsById = $derived(new Map(allGroups.map((g) => [g.id, g])))
</script>

{#snippet groupChips(options: { id: number; label: string }[])}
  <ul class="groups">
    {#each options as { id, label } (id)}
      {@const group = groupsById.get(id)!}
      <li>
        <button type="button" aria-haspopup="dialog" title="Edit, archive or delete" onclick={(event) => void openGroup(id, event.currentTarget)}>
          <!-- The name is written next to the mark, so screen readers need it only once. -->
          <span aria-hidden="true"><GroupMark groups={[group]} /></span>
          <span>{label}</span>
          <span class="empty">{taskCounts?.get(id) ?? group.taskCount}</span>
        </button>
      </li>
    {/each}
  </ul>
{/snippet}

<section>
  <h2 tabindex="-1" data-focus="groups">Groups</h2>
  {#if data.groups.length === 0}
    <p class="empty">{data.loading ? 'Loading…' : data.archivedGroups.length ? 'Every group is archived.' : 'No groups yet.'}</p>
  {:else}
    <!-- A group's taskCount comes from the API unfiltered, so say so rather than let it pass as filtered. -->
    {#if isFilterActive(filter)}
      <p class="empty">These counts ignore the search and filter.</p>
    {/if}
    {@render groupChips(groupOptions(data.groups))}
  {/if}
  {#if data.archivedGroups.length > 0}
    <details class="more">
      <summary>Archived ({data.archivedGroups.length})</summary>
      <!-- Labelled from every group, so an archived child still shows its parent. -->
      {@render groupChips(groupOptions(allGroups).filter((o) => groupsById.get(o.id)?.archived))}
    </details>
  {/if}
</section>

<style>
  section {
    min-width: 0;
  }

  h2 {
    margin: 0 0 0.5rem;
    font-size: 1rem;
  }

  ul {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  .empty {
    margin: 0;
    color: var(--muted);
  }

  button {
    display: flex;
    align-items: center;
    gap: 0.375rem;
    padding: 0.25rem 0.6rem;
    text-align: left;
    background: transparent;
  }

  button:hover {
    border-color: var(--muted);
  }

  .more {
    margin-top: 0.75rem;
  }

  .more summary {
    color: var(--muted);
    cursor: pointer;
  }

  .more ul {
    margin-top: 0.5rem;
  }
</style>
