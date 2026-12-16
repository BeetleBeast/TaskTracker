<script lang="ts">
  import { t } from '../i18n'
  import { formatDate } from '../i18n/format'
  import type { Group, Task } from '../api/types'
  import { cardClickAction, cardKeyAction, isRepeatClick } from '../lib/card'
  import { cardContent, finishBadge } from '../lib/card-content'
  import { dueTime, isOverdue } from '../lib/due'
  import { isInGroup } from '../lib/groups'
  import type { DueLine } from '../lib/week'
  import { STATUS_LABELS } from '../lib/status'
  import { progressLabel } from '../lib/subtasks'
  import { data } from '../state/data.svelte'
  import { selected as selection, toggle } from '../state/selection.svelte'
  import { ui } from '../state/ui.svelte'
  import GroupMark from './GroupMark.svelte'
  import PriorityFlag from './PriorityFlag.svelte'
  import StatusGlyph from './StatusGlyph.svelte'

  let {
    task,
    groups,
    size = 'compact',
    selected = false,
    onselect,
    onopen,
    onremovegroup,
    onedit,
    onmenu,
    showContent = true,
    touchSelects = false,
    week,
  }: {
    task: Task
    /** The task's groups, resolved from `task.groupIds` by the caller. */
    groups: Group[]
    size?: 'chip' | 'compact' | 'full'
    selected?: boolean
    /** Ctrl, Cmd or Shift-click, or Space on the focused card; any click and Enter too without `onopen`. */
    onselect?: (e: MouseEvent | KeyboardEvent) => void
    /** A click, or Enter on the focused card. Gets the card, to give the focus back to. */
    onopen?: (card: HTMLElement) => void
    /** Where the marks show (size 'full'), puts a button beside each to take the task out of that group. */
    onremovegroup?: (groupId: number) => void
    /** E on the focused card. Gets the card, to give the focus back to. */
    onedit?: (card: HTMLElement) => void
    /** A right-click, the menu key or Shift+F10 on the card. Gets the card, to give the focus back to. */
    onmenu?: (event: MouseEvent, card: HTMLElement) => void
    /** Whether a task's description, tags, links and wait are shown, where the size has room. */
    showContent?: boolean
    /** Where holding a card selects it, so that while cards are selected a tap adds or removes one. */
    touchSelects?: boolean
    /**
     * On the Dashboard: how late the task is and when it is due, and a note such as "planned Mon 7". They
     * take the place of the date and the overdue mark, and the title wraps.
     */
    week?: DueLine & { note: string | null }
  } = $props()

  const interactive = $derived(onselect !== undefined || onopen !== undefined)
  const removable = $derived(onremovegroup !== undefined && size === 'full' && groups.length > 0)
  const extra = $derived(showContent && size !== 'chip' ? cardContent(task) : null)
  const finishes = $derived(size === 'chip' ? null : finishBadge(task, data.milestones))

  /** Whether the last press was a finger or a pen: not every browser says so on the click itself. */
  let touched = false

  function onclick(event: MouseEvent & { currentTarget: HTMLElement }) {
    const can = { open: onopen !== undefined, select: onselect !== undefined }
    // A key press has no pointer (detail 0).
    const action = cardClickAction(event, can, touchSelects && touched && event.detail > 0 && selection.size > 0)
    if (action === 'open') onopen!(event.currentTarget)
    else if (action === 'select') onselect!(event)
    else if (action === 'toggle') toggle(task.id)
  }

  // Not a button element: it could not hold what the card may need to.
  function onkeydown(event: KeyboardEvent) {
    if (event.target !== event.currentTarget) return
    const plain = !event.ctrlKey && !event.metaKey && !event.altKey
    const can = { open: onopen !== undefined, select: onselect !== undefined, edit: onedit !== undefined && plain }
    const action = cardKeyAction(event.key, event.repeat, can)
    if (!action) return
    // Space would scroll the page.
    event.preventDefault()
    if (action === 'open') onopen!(event.currentTarget as HTMLElement)
    else if (action === 'select') onselect!(event)
    else if (action === 'edit') onedit!(event.currentTarget as HTMLElement)
  }

  const overdue = $derived(isOverdue(task, new Date()))
  const dimmed = $derived(
    ui.highlightGroupId !== null &&
      !isInGroup(task.groupIds, ui.highlightGroupId, [...data.groups, ...data.archivedGroups]),
  )
  const due = $derived(task.dueDate === null ? null : new Date(task.dueDate))
  const chipTitle = $derived(size === 'chip' ? `${task.title} (${STATUS_LABELS[task.status]})` : undefined)

  const timeText = $derived(dueTime(task.dueDate))

  function shortDate(date: Date): string {
    const year = date.getFullYear() === new Date().getFullYear() ? undefined : 'numeric'
    return formatDate(date, { day: 'numeric', month: 'short', year })
  }
</script>

{#snippet overdueMark()}
  <span class="overdue" title={t.tasks.card.overdue}>
    <span aria-hidden="true">!</span>
    <span class="sr-only">{t.tasks.card.overdue}</span>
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
      <span class={['title', { wrap: week }]} title={task.title}>{task.title}</span>
    </span>
    {#if extra?.description}
      <span class="description" style:--lines={extra.descriptionLines}>{extra.description}</span>
    {/if}
    {#if extra?.info}
      <span class="info">{extra.info}</span>
    {/if}
    {#if week}
      <span class="weekline">
        {#if week.late}
          <span class="overdue"><span aria-hidden="true">!</span> {week.late}</span>
        {/if}
        {#if week.due}<span>{week.due}</span>{/if}
        {#if week.note}<span>{week.note}</span>{/if}
      </span>
    {/if}
    <span class="row meta">
      {#if due && !week}
        <time datetime={task.dueDate}>{shortDate(due)}{timeText ? ` ${timeText}` : ''}</time>
      {/if}
      {#if overdue && !week}
        {@render overdueMark()}
      {/if}
      {#if task.subtaskCount > 0}
        <span title={t.tasks.card.subtasksDone(progressLabel(task.subtasksDone, task.subtaskCount))}>
          {progressLabel(task.subtasksDone, task.subtaskCount)}<span class="sr-only">&nbsp;{t.tasks.card.subtasksDoneAfter}</span>
        </span>
      {/if}
      {#if task.priority !== null}
        <PriorityFlag priority={task.priority} />
      {/if}
      {#if finishes}
        <span class="finishes" title={t.tasks.card.finishes}>{finishes}</span>
      {/if}
      {#if !removable && groups.length > 0}
        <span class="end"><GroupMark {groups} /></span>
      {/if}
    </span>
  {/if}
{/snippet}

{#snippet card()}
  <!-- It takes focus only when it has the button role, which the compiler cannot see. -->
  <!-- svelte-ignore a11y_no_noninteractive_tabindex -->
  <div
    class={['card', size, { selected, dimmed }]}
    role={interactive ? 'button' : undefined}
    tabindex={interactive ? 0 : undefined}
    aria-pressed={onselect ? selected : undefined}
    title={chipTitle}
    onclick={interactive ? onclick : undefined}
    onpointerdown={(event) => (touched = event.pointerType !== 'mouse')}
    onkeydown={interactive ? onkeydown : undefined}
    oncontextmenu={onmenu ? (event) => onmenu(event, event.currentTarget) : undefined}
  >
    {@render content()}
  </div>
{/snippet}

{#if removable}
  <!-- The buttons lie over the card but outside it: a button cannot hold other buttons. -->
  <div class="frame">
    {@render card()}
    <span class={['removals', { dimmed }]}>
      {#each groups.slice(0, 3) as group (group.id)}
        <span class="removal">
          <GroupMark groups={[group]} />
          <button
            type="button"
            class="remove"
            aria-label={t.tasks.card.removeFrom(group.name)}
            title={t.tasks.card.removeFrom(group.name)}
            onclick={(event) => !isRepeatClick(event) && onremovegroup!(group.id)}>×</button
          >
        </span>
      {/each}
      {#if groups.length > 3}
        <span>+{groups.length - 3}</span>
      {/if}
    </span>
  </div>
{:else}
  {@render card()}
{/if}

<style>
  /* Fits the group map's 160 x 44 card slot. Text stays neutral, never tinted by a group. */
  .card {
    position: relative;
    box-sizing: border-box;
    display: flex;
    flex-direction: column;
    justify-content: center;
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

  .card[role='button'] {
    cursor: pointer;
    /* A double click would otherwise select the text, and a long press offer to. */
    user-select: none;
    -webkit-user-select: none;
    -webkit-touch-callout: none;
  }

  .selected {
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

  .title.wrap {
    white-space: normal;
    overflow-wrap: anywhere;
  }

  /* Lateness, due date and note, each on a line of its own when the column is narrow. */
  .weekline {
    display: flex;
    flex-wrap: wrap;
    gap: 0 0.5rem;
    color: var(--muted);
    font-size: 0.75rem;
  }

  .finishes {
    min-width: 0;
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

  /* At most three lines between them, whatever is in them. */
  .description {
    display: -webkit-box;
    -webkit-box-orient: vertical;
    -webkit-line-clamp: var(--lines);
    line-clamp: var(--lines);
    overflow: hidden;
    overflow-wrap: anywhere;
    flex: none;
    font-size: 0.75rem;
    line-height: 0.9375rem;
  }

  .info {
    flex: none;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
    color: var(--muted);
    font-size: 0.75rem;
    line-height: 0.9375rem;
  }

  .end {
    display: flex;
    flex: none;
    margin-left: auto;
  }

  .overdue {
    color: var(--overdue);
    font-weight: 800;
  }

  .frame {
    position: relative;
    display: flex;
    flex-direction: column;
    min-width: 0;
  }

  .frame > .card {
    flex: 1;
  }

  /* Where the mark would be. */
  .removals {
    position: absolute;
    right: 0.25rem;
    bottom: 1px;
    display: flex;
    align-items: center;
    gap: 0.25rem;
    font-size: 0.75rem;
    background: var(--bg);
  }

  .removal {
    display: flex;
    align-items: center;
  }

  /*
   * Shown only where the card is pointed at, focused or selected (a tap selects): all the time they
   * would cover the date.
   */
  .frame:not(:hover, :focus-within, :has(> .selected)) .remove {
    display: none;
  }

  .remove {
    min-width: 1rem;
    height: 1.125rem;
    padding: 0;
    line-height: 1;
    background: transparent;
    border: 0;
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
