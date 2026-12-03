<script lang="ts">
  import type { Task } from '../api/types'
  import GroupMark from '../components/GroupMark.svelte'
  import { matchGroups } from '../lib/group-map/find'
  import { groupOptions } from '../lib/groups'
  import { data } from '../state/data.svelte'
  import { addToGroups, changes } from '../state/group-changes.svelte'
  import { map } from '../state/map.svelte'
  import { closePopover } from '../state/popover.svelte'
  import { selected } from '../state/selection.svelte'

  // The keyboard and touch way to drop the selected tasks on a group. Only tasks on the map change,
  // as only they have been seen here.

  let text = $state('')

  const tasks = $derived<Task[]>([...selected].flatMap((id) => map.tasks.get(id) ?? []))
  const notOnMap = $derived(selected.size - tasks.length)
  const groupsById = $derived(new Map(data.groups.map((g) => [g.id, g])))
  const matches = $derived(matchGroups(groupOptions(data.groups), text))
  const blocked = $derived(changes.busy || tasks.length === 0)

  const count = (n: number) => `${n} selected ${n === 1 ? 'task' : 'tasks'}`

  function add(groupId: number) {
    if (blocked) return
    const chosen = tasks
    closePopover()
    // What became of it is said on the map, with Undo.
    void addToGroups(chosen, [groupId])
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
      {selected.size === 0
        ? 'Select tasks on the map first.'
        : 'None of the selected tasks is on the map.'}
    </p>
  {:else}
    <p>
      Adds to {count(tasks.length)} and keeps their other groups.
      {#if notOnMap > 0}
        {count(notOnMap)} not on the map {notOnMap === 1 ? 'stays as it is' : 'stay as they are'}.
      {/if}
    </p>
  {/if}
  {#if changes.busy}
    <p role="status">The last change is still saving.</p>
  {/if}
  <label>
    Group name
    <input type="text" autocomplete="off" bind:value={text} />
  </label>
  <p class="hint" role="status">
    {#if matches.length === 0}
      {data.groups.length === 0 ? 'No groups yet.' : 'No group matches.'}
    {:else if text.trim()}
      Enter adds {matches[0].label}.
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
