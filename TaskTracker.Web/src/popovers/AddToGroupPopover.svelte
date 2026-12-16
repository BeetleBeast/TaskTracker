<script lang="ts">
  import { t } from '../i18n'
  import type { Task } from '../api/types'
  import GroupMark from '../components/GroupMark.svelte'
  import { matchGroups } from '../lib/group-map/find'
  import { drawnParents } from '../lib/group-map/groups-layout'
  import { groupOptions } from '../lib/groups'
  import { offeredToAll } from '../lib/sharing'
  import { selectedCards } from '../state/board-cards.svelte'
  import { data } from '../state/data.svelte'
  import { addToGroups, changes } from '../state/group-changes.svelte'
  import { groupParents, map } from '../state/map.svelte'
  import { closePopover } from '../state/popover.svelte'
  import { selected } from '../state/selection.svelte'
  import { view } from '../state/view.svelte'

  // Adds the selected tasks to a group: from the Board, and on the Map the keyboard and touch way to
  // drop them on one. Only tasks with a card in that view change, as only they have been seen there.

  let text = $state('')

  const onBoard = $derived(view.current === 'board')
  const tasks = $derived<Task[]>(onBoard ? selectedCards() : [...selected].flatMap((id) => map.tasks.get(id) ?? []))
  const notShown = $derived(selected.size - tasks.length)
  const groupsById = $derived(new Map(data.groups.map((g) => [g.id, g])))
  /** Those every one of the tasks may be put in: a task of another account stays in its project. */
  const allowed = $derived(offeredToAll(tasks, data.groups))
  const matches = $derived(matchGroups(groupOptions(data.groups).filter((g) => allowed.has(g.id)), text))
  const blocked = $derived(changes.busy || tasks.length === 0)


  function add(groupId: number) {
    if (blocked) return
    const chosen = tasks
    closePopover()
    // The map's tree is that of its layout, which the Board may never have made.
    const parents = onBoard ? drawnParents([...data.groups, ...data.archivedGroups]) : groupParents()
    // What became of it is said in the view, with Undo.
    void addToGroups(chosen, [groupId], undefined, parents)
  }

  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    // With nothing typed, Enter would add whichever group sorts first.
    if (text.trim() && matches[0]) add(matches[0].id)
  }
</script>

<form {onsubmit}>
  {#if tasks.length === 0}
    <p>
      {selected.size === 0 ? t.manage.selectFirst(onBoard) : t.manage.noneSelectedHere(onBoard)}
    </p>
  {:else}
    <p>
      {t.manage.addsTo(tasks.length)}
      {#if notShown > 0}
        {t.manage.notHere(notShown, onBoard)}
      {/if}
    </p>
  {/if}
  {#if changes.busy}
    <p role="status">{t.manage.stillSaving}</p>
  {/if}
  <label>
    {t.manage.groupName}
    <input type="text" autocomplete="off" bind:value={text} />
  </label>
  <p class="hint" role="status">
    {#if matches.length === 0}
      {data.groups.length === 0 ? t.manage.noGroupsYet : t.manage.noGroupMatches}
    {:else if text.trim()}
      {t.manage.enterAdds(matches[0].label)}
    {/if}
  </p>
  <ul>
    {#each matches as { id, label } (id)}
      <li>
        <button type="button" disabled={blocked} onclick={() => add(id)}>
          <span aria-hidden="true"><GroupMark groups={[groupsById.get(id)!]} /></span>
          {label}
        </button>
      </li>
    {/each}
  </ul>
</form>

<style>
  p {
    margin: 0;
  }

  .hint {
    min-height: 1.5em;
    font-size: 0.875rem;
    color: var(--muted);
  }

  ul {
    display: grid;
    gap: 0.25rem;
    max-height: 14rem;
    margin: 0;
    /* Room for the focus outline, which the scroll box would clip. */
    padding: 0.25rem;
    overflow: auto;
    list-style: none;
  }

  li button {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    width: 100%;
    text-align: left;
  }
</style>
