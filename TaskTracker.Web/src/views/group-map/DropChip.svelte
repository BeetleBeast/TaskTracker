<script lang="ts">
  import type { Group } from '../../api/types'
  import { groupColor, textOn } from '../../lib/colors'
  import { dropText } from '../../lib/group-map/drag'

  // What letting go of a drag would do, beside the pointer.
  let {
    kept,
    added,
    count,
    note,
  }: {
    /** The groups the changing tasks have and keep. */
    kept: Group[]
    /** The groups being added; those dropped on when nothing would change. */
    added: Group[]
    /** How many tasks would change. */
    count: number
    note?: string
  } = $props()

  const SHOWN = 6
</script>

<div class="drop-chip">
  {#if count > 0}
    <div class="groups">
      {#each kept.slice(0, SHOWN) as group (group.id)}
        <span class="group kept">{group.name}</span>
      {/each}
      {#if kept.length > SHOWN}
        <span class="group kept">+{kept.length - SHOWN}</span>
      {/if}
      {#each added as group (group.id)}
        <span class="group" style:background={groupColor(group)} style:color={textOn(groupColor(group))}>
          + {group.name}
        </span>
      {/each}
    </div>
  {/if}
  <p>{dropText(added.map((g) => g.name), count)}</p>
  {#if note}
    <p class="note">{note}</p>
  {/if}
</div>

<style>
  .drop-chip {
    display: grid;
    gap: 0.25rem;
    padding: 0.375rem 0.5rem;
    font-size: 0.8125rem;
    line-height: 1.35;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.5rem;
    box-shadow: 0 0.25rem 0.75rem rgb(0 0 0 / 0.25);
  }

  .groups {
    display: flex;
    flex-wrap: wrap;
    gap: 0.25rem;
  }

  .group {
    padding: 0 0.375rem;
    border: 1px solid transparent;
    border-radius: 1rem;
    font-weight: 600;
  }

  .kept {
    color: var(--muted);
    border-color: var(--border);
    font-weight: 400;
  }

  p {
    margin: 0;
  }

  .note {
    color: var(--muted);
  }
</style>
