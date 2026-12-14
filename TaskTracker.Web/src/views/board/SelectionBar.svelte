<script lang="ts">
  import { tick } from 'svelte'
  import type { Status, Task } from '../../api/types'
  import { moveChoices } from '../../lib/board-selection'
  import { isRepeatClick } from '../../lib/card'
  import { STATUS_LABELS } from '../../lib/status'
  import Dropdown from '../../popovers/task/Dropdown.svelte'
  import { selectedCards } from '../../state/board-cards.svelte'
  import { changes } from '../../state/group-changes.svelte'
  import { openPopover, popover } from '../../state/popover.svelte'
  import { clearSelection, selected } from '../../state/selection.svelte'
  import { canDelete } from '../../lib/sharing'
  import { askWait, deleteTasks, moveTasks, statusNotice } from '../../state/status-changes.svelte'

  // What can be done with the selected cards at once. Only tasks with a card on the Board are changed,
  // as only they are in sight.

  const tasks = $derived(selectedCards())
  const elsewhere = $derived(selected.size - tasks.length)
  const them = $derived(tasks.length === 1 ? 'it' : 'them')
  const count = $derived(`${tasks.length} ${tasks.length === 1 ? 'task' : 'tasks'}`)

  // A change under way is about to replace the versions the next one would be based on.
  const busy = $derived(statusNotice.busy || changes.busy)

  let confirming = $state(false)
  let keep = $state<HTMLButtonElement>()
  let remove = $state<HTMLButtonElement>()

  $effect(() => {
    if (tasks.length === 0) confirming = false
  })

  /** Popovers this bar opens, which leave it in sight. Any other would be partly under it. */
  const covered = $derived(popover.open !== null && popover.open !== 'addToGroup' && popover.open !== 'waiting')

  async function askDelete() {
    confirming = true
    await tick()
    // The harmless answer, so that a second Enter does not delete.
    keep?.focus()
  }

  async function keepThem() {
    confirming = false
    await tick()
    remove?.focus()
  }

  function onkeydown(event: KeyboardEvent) {
    if (event.key !== 'Escape' || !confirming) return
    // Or the selection would be cleared as well.
    event.preventDefault()
    void keepThem()
  }

  function move(to: Status, all: Task[], allowed: Task[]) {
    if (to === 'Waiting') askWait(allowed, document.activeElement as HTMLElement | null)
    // All of them, so that those which cannot move there are counted.
    else void moveTasks(all, to)
  }

  function doDelete(event: MouseEvent) {
    // A double click on "Delete…" lands here.
    if (isRepeatClick(event)) return
    confirming = false
    void deleteTasks(tasks)
  }
</script>

{#if tasks.length > 0}
  <!-- Using it must not close a popover it opened, nor lose the cards' selection. -->
  <!-- svelte-ignore a11y_no_noninteractive_element_interactions -->
  <div class={['bar', { covered }]} role="group" aria-label="Selected tasks" {onkeydown}>
    {#if confirming}
      <span class="question" role="alert">Delete {count}? This cannot be undone.</span>
      <button type="button" class="danger" disabled={busy} onclick={doDelete}>Delete</button>
      <button type="button" bind:this={keep} onclick={keepThem}>Keep {them}</button>
    {:else}
      <span class="count" role="status">{tasks.length} selected</span>
      {#if elsewhere > 0}
        <span class="elsewhere">{elsewhere} more not on the Board {elsewhere === 1 ? 'stays as it is' : 'stay as they are'}</span>
      {/if}
      <Dropdown disabled={busy}>
        {#snippet label()}Move to ▾{/snippet}
        {#snippet children(close)}
          {#each moveChoices(tasks) as choice (choice.to)}
            <button
              type="button"
              class="option"
              onclick={() => {
                close()
                move(choice.to, tasks, choice.tasks)
              }}
            >
              {STATUS_LABELS[choice.to]}
              {#if choice.tasks.length < tasks.length}
                <span class="hint">{choice.tasks.length} of {tasks.length}</span>
              {/if}
            </button>
          {/each}
        {/snippet}
      </Dropdown>
      <button
        type="button"
        aria-haspopup="dialog"
        aria-expanded={popover.open === 'addToGroup'}
        onclick={(event) => openPopover('addToGroup', event.currentTarget)}
      >
        Add to group
      </button>
      {#if tasks.every(canDelete)}
        <button type="button" bind:this={remove} disabled={busy} onclick={askDelete}>Delete…</button>
      {/if}
      <button type="button" class="quiet" aria-keyshortcuts="Escape" onclick={clearSelection}>Clear</button>
    {/if}
  </div>
{/if}

<style>
  .bar {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: center;
    gap: 0.5rem;
    padding: 0.4rem 0.5rem 0.4rem 0.75rem;
    background: var(--surface);
    border: 1px solid var(--accent);
    border-radius: 0.6rem;
    box-shadow: 0 0.25rem 0.75rem rgb(0 0 0 / 0.25);
  }

  .bar.covered {
    display: none;
  }

  .count {
    font-weight: 600;
  }

  .elsewhere {
    font-size: 0.875rem;
    color: var(--muted);
  }

  .danger {
    color: var(--error);
    border-color: var(--error);
  }

  .quiet {
    color: var(--muted);
    background: transparent;
    border-color: transparent;
  }
</style>
