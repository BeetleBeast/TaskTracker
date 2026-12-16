<script lang="ts">
  import { t } from '../i18n'
  import { formatDateTime } from '../i18n/format'
  import { tick, untrack } from 'svelte'
  import { getTask } from '../api/tasks'
  import type { Task } from '../api/types'
  import StatusGlyph from '../components/StatusGlyph.svelte'
  import { isRepeatClick } from '../lib/card'
  import { isTextEntry } from '../lib/group-map/drag'
  import { progressLabel, tally } from '../lib/subtasks'
  import { taskFacts } from '../lib/task-facts'
  import { patchOf } from '../lib/task-edit'
  import { data } from '../state/data.svelte'
  import { popover } from '../state/popover.svelte'
  import { moveTasks, statusNotice } from '../state/status-changes.svelte'
  import { loadSubtasks, subtasks } from '../state/subtasks.svelte'
  import { extras, loadExtras } from '../state/task-extras.svelte'
  import { closeTask, editor, openTask, refreshTask, startEditing } from '../state/task-popover.svelte'
  import FormProblems from './FormProblems.svelte'
  import History from './task/History.svelte'

  // A task to read. Nothing here changes it but the two labelled buttons at the bottom.

  const task = $derived(editor.task)
  const finished = $derived(task?.status === 'Done' || task?.status === 'Cancelled')
  const parent = $derived(task && subtasks.of === task.id ? subtasks.parent : null)
  const items = $derived(task && subtasks.of === task.id ? subtasks.items : [])
  const count = $derived(tally(items))
  const unsaved = $derived(task && editor.form ? Object.keys(patchOf(task, editor.form)).length > 0 : false)
  const notes = $derived(task && extras.of === task.id ? [...extras.notes].reverse() : [])
  const links = $derived(task?.links ?? [])

  let blockers = $state<Record<number, string>>({})
  let tab = $state<'notes' | 'links' | 'history'>('notes')

  const facts = $derived(
    task
      ? taskFacts(task, {
          groups: [...data.groups, ...data.archivedGroups],
          milestones: data.milestones,
          blockers: new Map(Object.entries(blockers).map(([id, title]) => [Number(id), title])),
        })
      : [],
  )

  const when = (value: string) =>
    formatDateTime(new Date(value), { weekday: 'short', day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' })

  // Read again whenever something was saved.
  $effect(() => {
    void data.revision
    void task?.id
    void task?.parentId
    untrack(() => {
      if (task) void loadSubtasks(task)
    })
  })

  $effect(() => {
    void data.revision
    const id = task?.id
    untrack(() => {
      if (id !== undefined) void loadExtras(id)
    })
  })

  let seen = untrack(() => data.revision)
  $effect(() => {
    if (data.revision === seen) return
    seen = data.revision
    untrack(() => void refreshTask())
  })

  $effect(() => {
    const ids = task?.blockedBy ?? []
    untrack(() => {
      for (const id of ids) {
        if (blockers[id] !== undefined) continue
        getTask(id)
          .then((blocker) => (blockers[id] = blocker.title))
          .catch(() => {})
      }
    })
  })

  /** Opens a subtask or the parent in this same window. */
  async function show(id: number) {
    await openTask(id, popover.opener)
    await tick()
    // The button that was pressed is gone, and the focus with it.
    document.querySelector<HTMLElement>('.popover')?.focus()
  }

  function move(event: MouseEvent, shown: Task) {
    if (isRepeatClick(event)) return
    const copy = $state.snapshot(shown) as Task
    closeTask()
    void moveTasks([copy], finished ? 'ToDo' : 'Done')
  }

  function onkeydown(event: KeyboardEvent) {
    if (event.key.toLowerCase() !== 'e' || event.ctrlKey || event.metaKey || event.altKey || event.repeat) return
    if (event.defaultPrevented || popover.open !== 'view' || (event.target instanceof Element && isTextEntry(event.target))) return
    event.preventDefault()
    startEditing()
  }
</script>

<svelte:window {onkeydown} />

{#if editor.loading}
  <p>{t.form.loading}</p>
{:else if !task}
  <FormProblems problems={editor.problems} />
{:else}
  <div class="window">
    {#if unsaved}
      <p class="note">{t.form.unsavedChanges} <button type="button" class="link" onclick={startEditing}>{t.form.continueEditing}</button></p>
    {/if}
    <div class="cols">
      <div class="main">
        {#if parent}
          <button type="button" class="back link" onclick={() => show(parent.id)}>← {parent.title}</button>
        {:else if task.hiddenParent}
          <p class="muted">{t.form.privateParent}</p>
        {/if}
        <h3 class="title"><StatusGlyph status={task.status} size={18} /> <span>{task.title}</span></h3>
        {#if task.description}
          <p class="description">{task.description}</p>
        {/if}

        {#if items.length > 0}
          <section aria-label={t.form.subtasks}>
            <h4>{count.total > 0 ? t.form.subtasksProgress(progressLabel(count.done, count.total)) : t.form.subtasks}</h4>
            <ul class="subtasks">
              {#each items as sub (sub.id)}
                <li>
                  <StatusGlyph status={sub.status} size={14} />
                  <button type="button" class="sub" onclick={() => show(sub.id)}>{sub.title}</button>
                </li>
              {/each}
            </ul>
            {#if subtasks.total > items.length}
              <p class="muted">{t.form.showingFirst(items.length)}</p>
            {/if}
          </section>
        {/if}

        <div class="tabs" role="tablist" aria-label={t.form.about}>
          <button type="button" role="tab" aria-selected={tab === 'notes'} onclick={() => (tab = 'notes')}>
            {t.form.notes}{notes.length ? ` ${notes.length}` : ''}
          </button>
          <button type="button" role="tab" aria-selected={tab === 'links'} onclick={() => (tab = 'links')}>
            {t.form.links}{links.length ? ` ${links.length}` : ''}
          </button>
          <button type="button" role="tab" aria-selected={tab === 'history'} onclick={() => (tab = 'history')}>{t.form.history}</button>
        </div>
        <div role="tabpanel">
          {#if extras.loadFailed && tab !== 'links'}
            <p class="error" role="alert">{t.form.extrasFailed}</p>
          {/if}
          {#if tab === 'notes'}
            {#if notes.length === 0}
              <p class="muted">{t.form.noNotes}</p>
            {:else}
              <ul class="notes">
                {#each notes as note (note.id)}
                  <li>
                    <p>{note.body}{#if note.kind}<span class="kind">{t.form.noteKinds[note.kind]}</span>{/if}</p>
                    <small>{when(note.createdAt)}</small>
                  </li>
                {/each}
              </ul>
            {/if}
          {:else if tab === 'links'}
            {#if links.length === 0}
              <p class="muted">{t.form.noLinks}</p>
            {:else}
              <ul class="links">
                {#each links as link, i (`${link.url}${i}`)}
                  <li><a href={link.url} target="_blank" rel="noopener noreferrer">{link.label || link.url}</a></li>
                {/each}
              </ul>
            {/if}
          {:else}
            <History {task} />
          {/if}
        </div>
      </div>

      <dl class="side">
        {#each facts as fact (fact.label)}
          <dt>{fact.label}</dt>
          <dd>
            {#if fact.href}
              <a href={fact.href} target="_blank" rel="noopener noreferrer">{fact.value} <span aria-hidden="true">↗</span></a>
            {:else}
              {fact.value}
            {/if}
          </dd>
        {/each}
      </dl>
    </div>

    <!-- Stays in sight however long the task is. -->
    <div class="footer">
      <button type="button" class="primary" disabled={statusNotice.busy} onclick={(event) => move(event, task)}>{finished ? t.tasks.moves.Reopen : t.tasks.moves.Complete}</button>
      <button type="button" aria-keyshortcuts="E" onclick={startEditing}>{t.tasks.menu.edit}</button>
      <span class="spacer"></span>
      <button type="button" class="quiet" onclick={closeTask}>{t.common.close}</button>
    </div>
  </div>
{/if}

<style>
  .window {
    display: grid;
    gap: 0.75rem;
  }

  p,
  h3,
  h4,
  dl {
    margin: 0;
  }

  .note,
  .muted,
  small,
  dt {
    color: var(--muted);
  }

  .note {
    font-size: 0.875rem;
  }

  .cols {
    display: grid;
    grid-template-columns: minmax(0, 1fr) 19rem;
    gap: 1.25rem;
  }

  .main {
    display: grid;
    gap: 0.75rem;
    align-content: start;
    min-width: 0;
  }

  .back {
    justify-self: start;
    max-width: 100%;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .title {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    font-size: 1.25rem;
    overflow-wrap: anywhere;
  }

  .description {
    white-space: pre-wrap;
    overflow-wrap: anywhere;
  }

  h4 {
    margin-bottom: 0.375rem;
    font-size: 0.875rem;
  }

  ul {
    display: grid;
    gap: 0.25rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  .subtasks li {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    min-width: 0;
  }

  /* Reads as the subtask's name, and opens it. */
  .sub {
    min-width: 0;
    padding: 0.125rem 0.25rem;
    text-align: left;
    overflow-wrap: anywhere;
    background: transparent;
    border: 0;
  }

  .sub:hover {
    text-decoration: underline;
  }

  .tabs {
    display: flex;
    gap: 1rem;
    border-bottom: 1px solid var(--border);
  }

  .tabs button {
    padding: 0.375rem 0;
    color: var(--muted);
    background: transparent;
    border: 0;
    border-radius: 0;
  }

  .tabs button[aria-selected='true'] {
    color: var(--fg);
    box-shadow: inset 0 -2px 0 var(--accent);
  }

  .notes {
    gap: 0.5rem;
  }

  .notes li {
    padding-left: 0.625rem;
    border-left: 2px solid var(--border);
  }

  .notes p {
    white-space: pre-wrap;
    overflow-wrap: anywhere;
  }

  .kind {
    margin-left: 0.375rem;
    padding: 0 0.4rem;
    font-size: 0.6875rem;
    background: var(--bg);
    border: 1px solid var(--border);
    border-radius: 999px;
  }

  a {
    color: var(--accent);
    overflow-wrap: anywhere;
  }

  .side {
    display: grid;
    grid-template-columns: auto minmax(0, 1fr);
    gap: 0.375rem 0.75rem;
    align-content: start;
    padding-left: 1.25rem;
    font-size: 0.875rem;
    border-left: 1px solid var(--border);
  }

  dd {
    margin: 0;
    overflow-wrap: anywhere;
  }

  @media (max-width: 52rem) {
    .cols {
      grid-template-columns: minmax(0, 1fr);
    }

    .side {
      padding: 0.75rem 0 0;
      border-left: 0;
      border-top: 1px solid var(--border);
    }
  }

  .footer {
    position: sticky;
    /* Down over the popover's own padding, so that nothing shows through under it. */
    bottom: -1rem;
    z-index: 1;
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem;
    margin: 0 -1rem -1rem;
    padding: 0.75rem 1rem 1rem;
    background: var(--surface);
    border-top: 1px solid var(--border);
  }

  .spacer {
    flex: 1;
  }

  .primary {
    font-weight: 600;
    color: var(--bg);
    background: var(--accent);
    border-color: var(--accent);
  }

  .quiet {
    color: var(--muted);
    background: transparent;
    border-color: transparent;
  }
</style>
