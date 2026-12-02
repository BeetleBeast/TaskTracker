<script lang="ts">
  import type { Group, Task } from '../api/types'
  import { isOverdue } from '../lib/due'
  import { isInGroup } from '../lib/groups'
  import { STATUS_LABELS } from '../lib/status'
  import { data } from '../state/data.svelte'
  import { ui } from '../state/ui.svelte'
  import GroupMark from './GroupMark.svelte'
  import StatusGlyph from './StatusGlyph.svelte'

  let {
    task,
    groups,
    size = 'compact',
    selected = false,
    onselect,
  }: {
    task: Task
    /** The task's groups, resolved from `task.groupIds` by the caller. */
    groups: Group[]
    size?: 'chip' | 'compact' | 'full'
    selected?: boolean
    onselect?: (e: MouseEvent) => void
  } = $props()

  const overdue = $derived(isOverdue(task, new Date()))
  const dimmed = $derived(
    ui.highlightGroupId !== null && !isInGroup(task.groupIds, ui.highlightGroupId, data.groups),
  )
  const due = $derived(task.dueDate === null ? null : new Date(task.dueDate))
  const chipTitle = $derived(size === 'chip' ? `${task.title} (${STATUS_LABELS[task.status]})` : undefined)

  function shortDate(date: Date): string {
    const year = date.getFullYear() === new Date().getFullYear() ? undefined : 'numeric'
    return date.toLocaleDateString(undefined, { day: 'numeric', month: 'short', year })
  }
</script>

{#snippet overdueMark()}
  <span class="overdue" title="Overdue">
    <span aria-hidden="true">!</span>
    <span class="sr-only">Overdue</span>
  </span>
{/snippet}

{#snippet content()}
  {#if size === 'chip'}
    <span class="bar" style:background="var(--status-{task.status})"></span>
    <StatusGlyph status={task.status} size={32} />
    <span class="sr-only">{task.title}</span>
    {#if overdue}
      {@render overdueMark()}
    {/if}
  {:else}
    <span class="row">
      <StatusGlyph status={task.status} size={14} />
      <span class="title" title={task.title}>{task.title}</span>
    </span>
    <span class="row meta">
      {#if due}
        <time datetime={task.dueDate}>{shortDate(due)}</time>
      {/if}
      {#if overdue}
        {@render overdueMark()}
      {/if}
      {#if size === 'full'}
        {#if task.priority !== null}
          <span title="Priority {task.priority}">
            <span aria-hidden="true">P{task.priority}</span>
            <span class="sr-only">Priority {task.priority}</span>
          </span>
        {/if}
        <span class="end"><GroupMark {groups} /></span>
      {/if}
    </span>
  {/if}
{/snippet}

{#if onselect}
  <button
    type="button"
    class={['card', size, { selected, dimmed }]}
    aria-pressed={selected}
    title={chipTitle}
    onclick={onselect}
  >
    {@render content()}
  </button>
{:else}
  <div class={['card', size, { selected, dimmed }]} title={chipTitle}>
    {@render content()}
  </div>
{/if}

<style>
  /* Fits the group map's 160 x 44 card slot. Text stays neutral, never tinted by a group. */
  .card {
    position: relative;
    box-sizing: border-box;
    display: flex;
    flex-direction: column;
    justify-content: center;
    /* A button would otherwise shrink its rows to their content. */
    align-items: stretch;
    gap: 0.125rem;
    width: 100%;
    min-width: 0;
    min-height: 2.75rem;
    overflow: hidden;
    padding: 0.125rem 0.5rem;
    font-size: 0.8125rem;
    line-height: 1.25;
    text-align: left;
    color: var(--fg);
    background: var(--bg);
    border: 1px solid var(--border);
    border-radius: 0.4rem;
  }

  .selected {
    /* Also replaces the underline app.css gives pressed buttons. */
    box-shadow: 0 0 0 2.5px var(--accent);
  }

  /* Keeps the focus outline apart from the selection ring. */
  .selected:focus-visible {
    outline-offset: 4px;
  }

  .dimmed {
    opacity: 0.35;
  }

  .row {
    display: flex;
    align-items: center;
    gap: 0.375rem;
    min-width: 0;
  }

  .title {
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .meta {
    min-height: 1rem;
    color: var(--muted);
    font-size: 0.75rem;
    white-space: nowrap;
  }

  .end {
    display: flex;
    margin-left: auto;
  }

  .overdue {
    color: var(--overdue);
    font-weight: 800;
  }

  .chip {
    flex-direction: row;
    justify-content: flex-start;
    align-items: center;
    gap: 0.375rem;
    padding: 0 0.5rem 0 0;
  }

  .bar {
    align-self: stretch;
    width: 0.75rem;
  }

  /* Large, because chips are only drawn zoomed far out. */
  .chip .overdue {
    margin-left: auto;
    font-size: 1.75rem;
    line-height: 1;
  }
</style>
