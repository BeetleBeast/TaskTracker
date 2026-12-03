<script lang="ts">
  import { tick, untrack } from 'svelte'
  import { milestoneOptions } from '../lib/groups'
  import { ALL_STATUSES, STATUS_LABELS } from '../lib/status'
  import { buttonsFor, canMove, type MoveButton } from '../lib/status-moves'
  import { data } from '../state/data.svelte'
  import { popover } from '../state/popover.svelte'
  import { askWait, moveTasks, statusNotice } from '../state/status-changes.svelte'
  import { loadSubtasks, subtasks } from '../state/subtasks.svelte'
  import { discardTask, editor, openTask, saveTask } from '../state/task-popover.svelte'
  import FormProblems from './FormProblems.svelte'
  import GroupChecks from './GroupChecks.svelte'
  import Subtasks from './Subtasks.svelte'

  const task = $derived(editor.task)
  /** A Done task takes no changes but to its groups and milestone. */
  const locked = $derived(task?.status === 'Done')
  const statuses = $derived(
    task ? ALL_STATUSES.filter((s) => s === task.status || (s !== 'Done' && canMove(task.status, s))) : [],
  )

  const parent = $derived(task && subtasks.of === task.id ? subtasks.parent : null)

  // Read again whenever something was saved.
  $effect(() => {
    void data.revision
    void task?.id
    void task?.parentId
    untrack(() => {
      if (task) void loadSubtasks(task)
    })
  })

  /** Opens a subtask or the parent in this same popover; what is typed here is kept. */
  async function show(id: number) {
    await openTask(id, popover.opener)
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

  const day = (value: string) =>
    new Date(value).toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric' })
</script>

{#if editor.loading}
  <p>Loading…</p>
{:else if !task || !editor.form}
  <FormProblems problems={editor.problems} />
{:else}
  <form {onsubmit}>
    {#if editor.changedElsewhere}
      <p class="error" role="alert">This task changed elsewhere. Check and save again.</p>
    {/if}
    {#if locked}
      <p>This task is done. Reopen it to change anything but its groups and milestone.</p>
    {/if}
    {#if parent}
      <button type="button" class="back" onclick={() => show(parent.id)}>← Parent: {parent.title}</button>
    {/if}
    <fieldset class="fields" disabled={locked}>
      <label>
        Title
        <input type="text" autocomplete="off" aria-required="true" bind:value={editor.form.title} />
      </label>
      <label>
        Description
        <textarea rows="4" bind:value={editor.form.description}></textarea>
      </label>
      <label>
        Status
        <select bind:value={editor.form.status}>
          {#each statuses as status (status)}
            <option value={status}>{STATUS_LABELS[status]}</option>
          {/each}
        </select>
      </label>
      {#if editor.form.status === 'Waiting'}
        <label>
          Waiting on
          <input type="text" autocomplete="off" maxlength="200" bind:value={editor.form.waitingOn} />
        </label>
        <label>
          Chase up on
          <input type="date" bind:value={editor.form.followUpDate} />
        </label>
      {/if}
      <label>
        Due date
        <input type="date" bind:value={editor.form.dueDate} />
      </label>
      <label>
        Priority (1 to 10)
        <input type="text" inputmode="numeric" autocomplete="off" bind:value={editor.form.priority} />
      </label>
      <label>
        Tags (comma separated)
        <input type="text" autocomplete="off" bind:value={editor.form.tags} />
      </label>
    </fieldset>
    <Subtasks {task} onshow={show} />
    <GroupChecks bind:selected={editor.form.groupIds} />
    <label>
      Milestone
      <select bind:value={editor.form.milestoneId}>
        <option value={null}>None</option>
        {#each milestoneOptions(data.milestones, data.groups) as { id, label } (id)}
          <option value={id}>{label}</option>
        {/each}
      </select>
    </label>

    <dl>
      <dt>Created</dt>
      <dd>{day(task.createdAt)}</dd>
      {#if task.completedAt}
        <dt>Completed</dt>
        <dd>{day(task.completedAt)}</dd>
      {/if}
      {#if task.assignee}
        <dt>Assignee</dt>
        <dd>{task.assignee}</dd>
      {/if}
      {#if task.progress !== null}
        <dt>Progress</dt>
        <dd>{task.progress}{task.progressTarget === null ? '' : ` of ${task.progressTarget}`} {task.progressUnit ?? ''}</dd>
      {/if}
      {#if task.recurrence}
        <dt>Repeats</dt>
        <dd>yes</dd>
      {/if}
      {#if task.reminders.length > 0}
        <dt>Reminders</dt>
        <dd>{task.reminders.length}</dd>
      {/if}
      {#if task.blockedBy.length > 0}
        <dt>Blocked by</dt>
        <dd>{task.blockedBy.length} {task.blockedBy.length === 1 ? 'task' : 'tasks'}{task.blocked ? ' (still open)' : ''}</dd>
      {/if}
      {#each task.links as link (link.url)}
        <dt>Link</dt>
        <dd><a href={link.url} target="_blank" rel="noopener noreferrer">{link.label || link.url}</a></dd>
      {/each}
    </dl>

    <!-- Stays in sight however long the task is. -->
    <div class="footer">
      <FormProblems problems={editor.problems} />
      <div class="actions">
        <button type="submit" disabled={editor.saving}>Save</button>
        <button type="button" onclick={discardTask}>Discard changes</button>
      </div>
      <div class="actions" role="group" aria-label="Move this task">
        {#each buttonsFor(task.status) as button (button.label)}
          <button type="button" disabled={editor.saving || statusNotice.busy} onclick={() => move(button)}>
            <!-- 'Cancel' alone would read as closing the popover. -->
          {button.label === 'Cancel' ? 'Cancel task' : button.label}
          </button>
        {/each}
      </div>
    </div>
  </form>
{/if}

<style>
  fieldset.fields {
    margin: 0;
    padding: 0;
    border: 0;
    min-width: 0;
  }

  textarea {
    resize: vertical;
  }

  .back {
    justify-self: start;
    max-width: 100%;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  dl {
    display: grid;
    grid-template-columns: auto 1fr;
    gap: 0.125rem 0.75rem;
    margin: 0;
    font-size: 0.8125rem;
    color: var(--muted);
  }

  dd {
    margin: 0;
    overflow-wrap: anywhere;
  }

  .footer {
    position: sticky;
    /* Down over the popover's own padding, so that nothing shows through under it. */
    bottom: -1rem;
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
    gap: 0.5rem;
  }
</style>
