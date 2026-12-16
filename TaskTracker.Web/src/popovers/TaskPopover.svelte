<script lang="ts">
  import { tick, untrack } from 'svelte'
  import { t } from '../i18n'
  import { buttonsFor, canSkip, type MoveButton } from '../lib/status-moves'
  import { canDelete } from '../lib/sharing'
  import { patchOf } from '../lib/task-edit'
  import { data } from '../state/data.svelte'
  import { popover } from '../state/popover.svelte'
  import { askWait, moveTasks, skipOccurrence, statusNotice } from '../state/status-changes.svelte'
  import { loadSubtasks, subtasks } from '../state/subtasks.svelte'
  import { deleteOpenTask, duplicateOpenTask, extras, loadExtras } from '../state/task-extras.svelte'
  import { closeTask, discardTask, editor, editTask, saveTask } from '../state/task-popover.svelte'
  import FormProblems from './FormProblems.svelte'
  import Subtasks from './Subtasks.svelte'
  import Dropdown from './task/Dropdown.svelte'
  import History from './task/History.svelte'
  import Links from './task/Links.svelte'
  import Notes from './task/Notes.svelte'
  import Properties from './task/Properties.svelte'

  const task = $derived(editor.task)
  /** A Done task takes no changes but to how it is filed and who did it. */
  const locked = $derived(task?.status === 'Done')
  const parent = $derived(task && subtasks.of === task.id ? subtasks.parent : null)
  const hasSubtasks = $derived(
    task !== null && (subtasks.of === task.id ? subtasks.total : task.subtaskCount) > 0,
  )
  const unsaved = $derived(task && editor.form ? Object.keys(patchOf(task, editor.form)).length : 0)
  const moves = $derived(task ? buttonsFor(task.status) : [])
  /** The likely next move gets the main button; the others go in the Move menu. */
  const main = $derived(moves.find((m) => m.label === 'Complete' || m.label === 'Reopen') ?? null)
  const others = $derived(moves.filter((m) => m !== main))

  let tab = $state<'notes' | 'links' | 'history'>('notes')
  let confirmingDelete = $state(false)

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
    const id = task?.id
    untrack(() => {
      confirmingDelete = false
      if (id !== undefined) void loadExtras(id)
    })
  })

  /** Opens a subtask or the parent in this same window; what is typed here is kept. */
  async function show(id: number) {
    await editTask(id, popover.opener)
    await tick()
    // The button that was pressed is gone, and the focus with it.
    document.querySelector<HTMLElement>('.popover')?.focus()
  }

  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    void saveTask()
  }

  /** Saves what was typed, then moves the task: a move must not lose the edits. */
  async function move(button: MoveButton) {
    const opener = popover.opener
    const saved = await saveTask(undefined, { keepStatus: true })
    if (!saved) return
    if (button.to === 'Waiting') askWait([saved], opener)
    else await moveTasks([saved], button.to)
  }

  /** Saves what was typed first, as a move does. */
  async function skip() {
    const saved = await saveTask(undefined, { keepStatus: true })
    if (saved) await skipOccurrence(saved)
  }

  const moveLabel = (button: MoveButton) =>
    // 'Cancel' alone would read as closing the window.
    button.label === 'Cancel' ? t.form.cancelTask : button.label === 'Complete' ? t.form.completeMark : t.tasks.moves[button.label]
</script>

{#if editor.loading}
  <p>{t.form.loading}</p>
{:else if !task || !editor.form}
  <FormProblems problems={editor.problems} />
{:else}
  <form class="window" {onsubmit}>
    {#if editor.changedElsewhere}
      <p class="error" role="alert">{t.form.changedElsewhere}</p>
    {/if}
    {#if locked}
      <p class="locked">{t.form.locked}</p>
    {/if}
    <div class="cols">
      <div class="main">
        {#if parent}
          <button type="button" class="back link" onclick={() => show(parent.id)}>← {parent.title}</button>
        {:else if task.hiddenParent}
          <p class="locked">{t.form.privateParent}</p>
        {/if}
        <input
          class="title"
          type="text"
          autocomplete="off"
          aria-label={t.form.title}
          aria-required="true"
          disabled={locked}
          bind:value={editor.form.title}
        />
        <textarea
          class="description"
          rows="3"
          aria-label={t.form.description}
          placeholder={t.form.addDescription}
          disabled={locked}
          bind:value={editor.form.description}
        ></textarea>
        <Subtasks {task} onshow={show} />

        <div class="tabs" role="tablist" aria-label={t.form.about}>
          <button type="button" role="tab" aria-selected={tab === 'notes'} onclick={() => (tab = 'notes')}>
            {t.form.notes}{extras.of === task.id && extras.notes.length ? ` ${extras.notes.length}` : ''}
          </button>
          <button type="button" role="tab" aria-selected={tab === 'links'} onclick={() => (tab = 'links')}>
            {t.form.links}{task.links.length ? ` ${task.links.length}` : ''}
          </button>
          <button type="button" role="tab" aria-selected={tab === 'history'} onclick={() => (tab = 'history')}>{t.form.history}</button>
        </div>
        <div role="tabpanel" class="tab-body">
          {#if extras.loadFailed && tab !== 'links'}
            <p class="error" role="alert">{t.form.extrasFailed}</p>
          {/if}
          {#if tab === 'notes'}
            <Notes taskId={task.id} />
            {#if extras.problem}<p class="error" role="alert">{extras.problem}</p>{/if}
          {:else if tab === 'links'}
            <Links {task} />
          {:else}
            <History {task} />
          {/if}
        </div>
      </div>
      <div class="side">
        <Properties {task} bind:form={editor.form} />
      </div>
    </div>

    <!-- Stays in sight however long the task is. -->
    <div class="footer">
      <FormProblems problems={editor.problems} />
      <div class="actions">
        {#if main}
          <button type="button" class="primary" disabled={editor.saving || statusNotice.busy} onclick={() => move(main)}>
            {moveLabel(main)}
          </button>
        {/if}
        {#if others.length > 0}
          <Dropdown disabled={editor.saving || statusNotice.busy}>
            {#snippet label()}{t.form.move}{/snippet}
            {#snippet children(close)}
              {#each others as button (button.label)}
                <button type="button" class="option" onclick={() => (close(), move(button))}>{moveLabel(button)}</button>
              {/each}
              {#if canSkip(task)}
                <button type="button" class="option" onclick={() => (close(), skip())}>{t.tasks.menu.skip}</button>
              {/if}
            {/snippet}
          </Dropdown>
        {/if}
        <span class="spacer"></span>
        {#if unsaved > 0}
          <span class="unsaved">{t.form.unsaved(unsaved)}</span>
          <button type="button" class="quiet" onclick={discardTask}>{t.form.discard}</button>
          <button type="submit" disabled={editor.saving}>{t.common.save}</button>
        {:else}
          <button type="button" class="quiet" onclick={closeTask}>{t.common.close}</button>
        {/if}
        <Dropdown class="quiet" title={t.form.moreActions}>
          {#snippet label()}<span aria-hidden="true">⋯</span><span class="sr-only">{t.form.moreActions}</span>{/snippet}
          {#snippet children(close)}
            {#if confirmingDelete}
              <p class="confirm">{t.form.confirmDelete(task.title)}</p>
              <button type="button" class="option danger" disabled={editor.saving} onclick={() => (close(), deleteOpenTask())}>{t.common.delete}</button>
              <button type="button" class="option" onclick={() => (confirmingDelete = false)}>{t.tasks.menu.keep(1)}</button>
            {:else}
              <button type="button" class="option" disabled={editor.saving} onclick={() => (close(), duplicateOpenTask(true))}>
                {t.tasks.menu.duplicate} {#if hasSubtasks}<span class="hint">{t.form.withSubtasks}</span>{/if}
              </button>
              {#if hasSubtasks}
                <button type="button" class="option" disabled={editor.saving} onclick={() => (close(), duplicateOpenTask(false))}>
                  {t.tasks.menu.duplicate} <span class="hint">{t.form.withoutSubtasks}</span>
                </button>
              {/if}
              {#if canDelete(task)}
                <button type="button" class="option danger" onclick={() => (confirmingDelete = true)}>{t.tasks.menu.deleteMore}</button>
              {/if}
            {/if}
          {/snippet}
        </Dropdown>
      </div>
    </div>
  </form>
{/if}

<style>
  .window {
    gap: 0.75rem;
  }

  .locked {
    margin: 0;
    color: var(--muted);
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

  .side {
    padding-left: 1.25rem;
    border-left: 1px solid var(--border);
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

  /* The title and description read as the task, not as a form. */
  .title,
  .description {
    width: 100%;
    background: transparent;
    border-color: transparent;
    border-radius: 0.4rem;
  }

  .title {
    padding: 0.25rem 0.4rem;
    font-size: 1.25rem;
    font-weight: 600;
  }

  .title:hover,
  .description:hover,
  .title:focus,
  .description:focus {
    border-color: var(--border);
  }

  .description {
    resize: vertical;
  }

  .back {
    max-width: 100%;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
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

  .footer {
    position: sticky;
    /* Down over the popover's own padding, so that nothing shows through under it. */
    bottom: -1rem;
    z-index: 1;
    display: grid;
    gap: 0.5rem;
    margin: 0 -1rem -1rem;
    padding: 0.75rem 1rem 1rem;
    background: var(--surface);
    border-top: 1px solid var(--border);
  }

  .actions {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem;
  }

  .spacer {
    flex: 1;
  }

  /* Phones: closer, so that the last button stays on the line, also with the longer Dutch and French words. */
  @media (max-width: 26rem) {
    .actions {
      gap: 0.25rem;
    }

    .actions :global(button) {
      padding-inline: 0.375rem;
    }
  }

  .unsaved {
    color: var(--muted);
    font-size: 0.875rem;
  }

  .primary {
    font-weight: 600;
    color: var(--bg);
    background: var(--accent);
    border-color: var(--accent);
  }

  .quiet,
  .actions :global(.trigger.quiet) {
    color: var(--muted);
    background: transparent;
    border-color: transparent;
  }

  .confirm {
    margin: 0.25rem 0.5rem;
  }
</style>
