<script lang="ts">
  import GroupMark from '../../components/GroupMark.svelte'
  import { t } from '../../i18n'
  import { isFilterActive } from '../../lib/filter'
  import { groupOptions } from '../../lib/groups'
  import { data } from '../../state/data.svelte'
  import { filter } from '../../state/filter.svelte'
  import { openGroup } from '../../state/manage.svelte'
  import { openPopover } from '../../state/popover.svelte'

  let { taskCounts }: { taskCounts: ReadonlyMap<number, number> | null } = $props()

  const allGroups = $derived([...data.groups, ...data.archivedGroups])
  const groupsById = $derived(new Map(allGroups.map((g) => [g.id, g])))
</script>

{#snippet groupChips(options: { id: number; label: string }[])}
  <ul class="groups">
    {#each options as { id, label } (id)}
      {@const group = groupsById.get(id)!}
      <li>
        <button type="button" aria-haspopup="dialog" title={group.shared?.role === 'member' ? t.manage.sharedBy(group.shared.ownerName) : t.views.editGroup} onclick={(event) => void openGroup(id, event.currentTarget)}>
          <!-- The name is written next to the mark, so screen readers need it only once. -->
          <span aria-hidden="true"><GroupMark groups={[group]} /></span>
          <span>{label}</span>
          {#if group.shared}
            <span class="whose">{group.shared.role === 'owner' ? t.views.shared : t.views.byOwner(group.shared.ownerName)}</span>
          {/if}
          <span class="empty">{taskCounts?.get(id) ?? group.taskCount}</span>
        </button>
      </li>
    {/each}
  </ul>
{/snippet}

<section>
  <div class="head">
    <h2 tabindex="-1" data-focus="groups">{t.tasks.facts.groups}</h2>
    <button type="button" class="link" aria-haspopup="dialog" onclick={(event) => openPopover('group', event.currentTarget)}>{t.views.newMore}</button>
  </div>
  {#if data.groups.length === 0}
    <p class="empty">{data.loading ? t.form.loading : data.archivedGroups.length ? t.views.everyArchived : t.manage.noGroupsYet}</p>
  {:else}
    <!-- A group's taskCount comes from the API unfiltered, so say so rather than let it pass as filtered. -->
    {#if isFilterActive(filter)}
      <p class="empty">{t.views.countsIgnore}</p>
    {/if}
    {@render groupChips(groupOptions(data.groups))}
  {/if}
  {#if data.archivedGroups.length > 0}
    <details class="more">
      <summary>{t.views.archivedCount(data.archivedGroups.length)}</summary>
      <!-- Labelled from every group, so an archived child still shows its parent. -->
      {@render groupChips(groupOptions(allGroups).filter((o) => groupsById.get(o.id)?.archived))}
    </details>
  {/if}
</section>

<style>
  section {
    min-width: 0;
  }

  .head {
    display: flex;
    align-items: baseline;
    justify-content: space-between;
    gap: 0.5rem;
    margin-bottom: 0.75rem;
  }

  .whose {
    color: var(--muted);
    font-size: 0.75rem;
  }

  h2 {
    margin: 0;
    font-size: 1rem;
  }

  .link {
    padding: 0;
    color: var(--accent);
    font: inherit;
    background: transparent;
    border: 0;
    cursor: pointer;
  }

  .link:hover {
    text-decoration: underline;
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

  li > button {
    display: flex;
    align-items: center;
    gap: 0.375rem;
    padding: 0.25rem 0.6rem;
    text-align: left;
    background: transparent;
  }

  li > button:hover {
    border-color: var(--muted);
  }

  .more {
    margin-top: 0.75rem;
    padding-top: 0.6rem;
    border-top: 1px solid var(--border);
  }

  .more summary {
    color: var(--muted);
    font-size: 0.8125rem;
    cursor: pointer;
  }

  .more ul {
    margin-top: 0.5rem;
  }
</style>
