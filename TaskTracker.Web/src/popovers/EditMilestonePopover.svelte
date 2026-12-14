<script lang="ts">
  import { tick, untrack } from 'svelte'
  import { listTasks } from '../api/tasks'
  import { OPEN_STATUSES, type Task } from '../api/types'
  import CalendarIcon from '../components/CalendarIcon.svelte'
  import ProgressBar from '../components/ProgressBar.svelte'
  import { dayLabel, dayPicks } from '../lib/day-picks'
  import { groupOptions, milestoneOptions } from '../lib/groups'
  import { changedFields, milestoneFormOf, milestoneUpdate, moveChoices, nextMilestone } from '../lib/manage'
  import { progressOf } from '../lib/milestones'
  import { STATUS_LABELS } from '../lib/status'
  import { data } from '../state/data.svelte'
  import { filter } from '../state/filter.svelte'
  import {
    addMilestoneTask,
    attachTask,
    closeMilestone,
    detachTask,
    deleteOpenMilestone,
    discardMilestone,
    milestoneEditor as editor,
    openMilestone,
    reachOpenMilestone,
    reopenOpenMilestone,
    saveMilestone,
  } from '../state/manage.svelte'
  import { drafts, openPopover, popover } from '../state/popover.svelte'
  import { moveTasks } from '../state/status-changes.svelte'
  import { openTask } from '../state/task-popover.svelte'
  import { goTo } from '../state/view.svelte'
  import FormProblems from './FormProblems.svelte'
  import HoldingTasks from './HoldingTasks.svelte'
  import Dropdown from './task/Dropdown.svelte'
  import { canManage, moveTargets, offeredGroups, offeredMilestones, projectOf } from '../lib/sharing'

  const picks = dayPicks(new Date())
  const milestone = $derived(editor.item)
  const form = $derived(editor.form)
  const holding = $derived(editor.holding)
  const allGroups = $derived([...data.groups, ...data.archivedGroups])
  const groupName = $derived(groupOptions(allGroups).find((g) => g.id === form?.groupId)?.label ?? '')
  const group = $derived(allGroups.find((g) => g.id === milestone?.groupId))
  /** In a project of another account, it stays among that project's groups. */
  const theirs = $derived(!!group?.shared && group.shared.role !== 'owner')
  const groups = $derived.by(() => {
    const projectIds = group?.shared ? [projectOf(group, allGroups).id] : []
    const offered = offeredGroups({ access: theirs ? 'coOwner' : null, groupIds: group ? [group.id] : [], projectIds }, data.groups)
    return theirs ? offered.filter((g) => g.shared) : offered
  })
  const unsaved = $derived(milestone && form ? changedFields(milestoneFormOf(milestone), form).length : 0)
  /** The milestone as it will be once what is typed is saved, which reaching does first. */
  const typed = $derived(
    milestone && form ? { ...milestone, groupId: form.groupId, targetDate: milestoneUpdate(milestone, form).targetDate ?? null } : null,
  )
  const choices = $derived(
    typed ? milestoneOptions(moveTargets(typed, moveChoices(typed, data.milestones), allGroups), allGroups) : [],
  )
  const next = $derived(typed ? nextMilestone(typed, data.milestones) : undefined)

  const isOpen = (t: Task) => (OPEN_STATUSES as readonly string[]).includes(t.status)
  /** Its tasks, open ones first. */
  const tasks = $derived(holding ? [...holding.tasks.filter(isOpen), ...holding.tasks.filter((t) => !isOpen(t))] : [])
  /** What can finish it: an open task of its own that does not repeat. */
  const finishers = $derived(tasks.filter((t) => isOpen(t) && t.recurrence === null))
  /** Progress as it shows while typing: the value set by hand, or its tasks' share. */
  const progress = $derived(
    milestone && form
      ? progressOf({ ...milestone, progressOverride: form.progressOverride, ...(holding ? { done: holding.done, open: holding.open } : {}) })
      : null,
  )
  /** Open tasks beside the chosen finish task. */
  const waitsOn = $derived(holding && form?.finishTaskId != null ? tasks.filter((t) => isOpen(t) && t.id !== form.finishTaskId).length : 0)
  /** The saved finish task, which the Finish button completes. */
  const finishTask = $derived(milestone?.finishTaskId != null ? holding?.tasks.find((t) => t.id === milestone.finishTaskId) : undefined)

  /** What is being typed into the task list's two boxes: a new task, or a search for one to attach. */
  let adding = $state<'new' | 'finish' | 'attach' | null>(null)
  let typedTitle = $state('')
  let found = $state<Task[]>([])
  let searching = 0

  let asking = $state<'reach' | 'delete' | null>(null)
  /** The milestone picked to take the open tasks; until then, the next one. */
  let picked = $state<number | null>(null)
  const moveTo = $derived(choices.some((c) => c.id === picked) ? picked : (next?.id ?? null))
  const open = $derived(holding?.open ?? 0)

  $effect(() => {
    void editor.id
    untrack(() => {
      asking = null
      picked = null
      adding = null
      typedTitle = ''
      found = []
    })
  })

  const tasksWord = (n: number) => (n === 1 ? 'task' : 'tasks')

  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    void saveMilestone()
  }

  async function show(id: number) {
    const opening = openMilestone(id, popover.opener)
    await tick()
    // The button that was pressed is gone, and the focus with it.
    document.querySelector<HTMLElement>('.popover')?.focus()
    await opening
  }

  function showOnBoard() {
    if (!milestone) return
    filter.milestoneId = milestone.id
    goTo('board')
    closeMilestone()
  }

  async function addTask(event: Event) {
    event.preventDefault()
    const title = typedTitle.trim()
    if (!title || editor.busy) return
    const made = await addMilestoneTask(title)
    if (!made) return
    if (adding === 'finish' && editor.form) editor.form.finishTaskId = made.id
    typedTitle = ''
    adding = null
  }

  async function search(text: string) {
    const mine = ++searching
    if (!text.trim()) return (found = [])
    try {
      const page = await listTasks({ search: text.trim(), status: [...OPEN_STATUSES], limit: 8 })
      // Only those that may be aimed at it: a task stays in its project, and with its owner.
      if (mine === searching && milestone)
        found = page.items.filter((t) => t.milestoneId !== milestone.id && offeredMilestones(t, [milestone], allGroups).length > 0)
    } catch {
      if (mine === searching) found = []
    }
  }

  async function attach(task: Task) {
    if (await attachTask(task)) {
      typedTitle = ''
      found = []
      adding = null
    }
  }

  function finish() {
    if (!finishTask) return
    const task = finishTask
    // The window closes: if other tasks are still open, the finish gate asks about them in its place.
    closeMilestone()
    void moveTasks([task], 'Done')
  }

  function addAnother() {
    if (!milestone) return
    drafts.milestone.groupId = milestone.groupId
    openPopover('milestone', popover.opener)
  }
</script>

{#snippet taskList()}
  {#if editor.holdingFailed}
    <p class="error" role="alert">Could not load its tasks.</p>
  {:else if holding}
    <HoldingTasks tasks={holding.tasks} total={holding.total} />
  {:else}
    <p class="note">Loading its tasks…</p>
  {/if}
{/snippet}

{#if !milestone || !form}
  {#if editor.loading}<p>Loading…</p>{/if}
  <FormProblems problems={editor.problems} />
{:else if !canManage(group)}
  <div class="manage">
    <h3 class="title">{milestone.name}</h3>
    {#if milestone.description}<p>{milestone.description}</p>{/if}
    <p class="note">
      {[groupName, milestone.targetDate ? dayLabel(milestone.targetDate.slice(0, 10)) : '', milestone.status === 'Reached' ? 'Reached' : ''].filter(Boolean).join(' · ')}
    </p>
    {@render taskList()}
    <div class="row actions">
      <button type="button" class="link" onclick={showOnBoard}>Show on the Board ›</button>
      <span class="spacer"></span>
      <button type="button" class="quiet" onclick={closeMilestone}>Close</button>
    </div>
  </div>
{:else}
  <form class="manage" {onsubmit}>
    {#if editor.changedElsewhere}
      <p class="error" role="alert">This milestone changed elsewhere. Check and try again.</p>
    {/if}
    {#if milestone.status === 'Reached'}
      <p class="note">
        Reached{milestone.reachedAt ? ` ${dayLabel(milestone.reachedAt.slice(0, 10))}` : ''}.
        <button type="button" class="link" disabled={editor.busy} onclick={() => void reopenOpenMilestone()}>Reopen</button>
      </p>
    {/if}
    <input class="big-input" type="text" autocomplete="off" aria-label="Milestone name" aria-required="true" bind:value={editor.form!.name} />
    <textarea rows="2" maxlength="500" aria-label="Description" placeholder="What is it?" bind:value={editor.form!.description}></textarea>
    <div class="chip-row">
      <Dropdown class="chip" filled={form.targetDate !== ''} title="Target date">
        {#snippet label()}<CalendarIcon /> {form.targetDate ? dayLabel(form.targetDate) : 'Target date'}{/snippet}
        {#snippet children(close)}
          {#each picks as pick (pick.label)}
            <button type="button" class="option" role="menuitemradio" aria-checked={form.targetDate === pick.date} onclick={() => ((editor.form!.targetDate = pick.date), close())}>
              {pick.label} <span class="hint">{dayLabel(pick.date)}</span>
            </button>
          {/each}
          <label class="pick">Pick a date <input type="date" bind:value={editor.form!.targetDate} /></label>
          {#if form.targetDate}
            <button type="button" class="option" onclick={() => ((editor.form!.targetDate = ''), close())}>No date</button>
          {/if}
        {/snippet}
      </Dropdown>
      <Dropdown class="chip" filled={form.groupId !== null} title="Group">
        {#snippet label()}<span aria-hidden="true">◼</span> {groupName || 'No group'}{/snippet}
        {#snippet children(close)}
          {#if !theirs}
            <button type="button" class="option" role="menuitemradio" aria-checked={form.groupId === null} onclick={() => ((editor.form!.groupId = null), close())}>No group</button>
          {/if}
          {#each groupOptions(groups) as { id, label } (id)}
            <button type="button" class="option" role="menuitemradio" aria-checked={form.groupId === id} onclick={() => ((editor.form!.groupId = id), close())}>{label}</button>
          {/each}
        {/snippet}
      </Dropdown>
    </div>

    {#if progress && milestone.status !== 'Reached'}
      <div class="progress">
        <ProgressBar
          percent={progress.percent}
          manual={progress.manual}
          label="Progress"
          onset={(value) => (editor.form!.progressOverride = value)}
        />
        <span class="note">
          {#if progress.manual}
            {progress.percent}% · set by you ·
            <button type="button" class="link" onclick={() => (editor.form!.progressOverride = null)}>↺ from tasks ({progress.done} of {progress.total})</button>
          {:else if progress.total === 0}
            No tasks yet · drag to set it by hand
          {:else}
            {progress.done} of {progress.total} {tasksWord(progress.total)} · {progress.percent}%
          {/if}
        </span>
      </div>

      <!-- Remade when the new-task box closes, so a cancelled “+ New finish task…” shows the choice again. -->
      {#key adding}
      <label class="prop">
        <span>Finished by</span>
        <select
          disabled={!holding}
          bind:value={
            () => form.finishTaskId,
            (v) => {
              if (v === -1) {
                adding = 'finish'
                typedTitle = ''
              } else editor.form!.finishTaskId = v
            }
          }
        >
          <option value={null}>{milestone.hiddenFinishTask ? 'A private task finishes it' : 'No finish task: reach it by hand'}</option>
          {#each finishers as task (task.id)}
            <option value={task.id}>⚑ {task.title}</option>
          {/each}
          {#if form.finishTaskId !== null && !finishers.some((t) => t.id === form.finishTaskId)}
            <option value={form.finishTaskId}>⚑ {milestone.finishTaskTitle ?? 'Its finish task'}</option>
          {/if}
          <option value={-1}>+ New finish task…</option>
        </select>
      </label>
      {/key}
      {#if form.finishTaskId !== null && holding}
        <p class="note">
          Done with that task, it is reached.
          {waitsOn > 0 ? `It waits on ${waitsOn} other open ${tasksWord(waitsOn)}.` : 'Nothing else is open: ready to finish.'}
        </p>
      {/if}
    {/if}

    <div class="tasks">
      <div class="row">
        <span class="note">
          {#if !holding}
            {editor.holdingFailed ? 'Could not load its tasks.' : 'Loading its tasks…'}
          {:else if holding.total === 0}
            No tasks yet.
          {:else}
            {holding.open} open · {holding.done} done{holding.total > holding.open + holding.done ? ` · ${holding.total - holding.open - holding.done} cancelled` : ''}
          {/if}
        </span>
        {#if holding && holding.open > 0}
          <button type="button" class="link" onclick={showOnBoard}>Show on the Board ›</button>
        {/if}
      </div>
      {#if tasks.length > 0}
        <ul class="task-list">
          {#each tasks as task (task.id)}
            <li class:closed={!isOpen(task)}>
              <button type="button" class="title" onclick={() => void openTask(task.id, popover.opener, undefined, task)}>
                {#if task.id === milestone.finishTaskId}<span title="Its finish task">⚑</span>{/if}
                {task.title}
              </button>
              <span class="note">{STATUS_LABELS[task.status]}</span>
              <button type="button" class="quiet remove" title="Take it off this milestone" aria-label="Take “{task.title}” off this milestone" disabled={editor.busy} onclick={() => void detachTask(task)}>×</button>
            </li>
          {/each}
        </ul>
        {#if holding && holding.total > holding.tasks.length}
          <p class="note">Showing {holding.tasks.length} of {holding.total}.</p>
        {/if}
      {/if}
      {#if adding === null}
        <div class="row">
          <button type="button" class="link" onclick={() => ((adding = 'new'), (typedTitle = ''))}>+ Add task</button>
          <button type="button" class="link" onclick={() => ((adding = 'attach'), (typedTitle = ''), (found = []))}>Attach existing…</button>
        </div>
      {:else if adding === 'attach'}
        <div class="row">
          <input
            type="search"
            autocomplete="off"
            aria-label="Find an open task"
            placeholder="Find an open task"
            bind:value={typedTitle}
            oninput={() => void search(typedTitle)}
            onkeydown={(e) => e.key === 'Escape' && (e.stopPropagation(), (adding = null))}
            {@attach (node) => node.focus()}
          />
          <button type="button" class="quiet" onclick={() => (adding = null)}>Cancel</button>
        </div>
        {#if found.length > 0}
          <ul class="task-list">
            {#each found as task (task.id)}
              <li>
                <button type="button" class="title" disabled={editor.busy} onclick={() => void attach(task)}>{task.title}</button>
                <span class="note">{task.milestoneId === null ? 'Attach' : 'Move here'}</span>
              </li>
            {/each}
          </ul>
        {:else if typedTitle.trim()}
          <p class="note">No open task matches.</p>
        {/if}
      {:else}
        <div class="row">
          <input
            type="text"
            autocomplete="off"
            maxlength="200"
            aria-label={adding === 'finish' ? 'New finish task' : 'New task'}
            placeholder={adding === 'finish' ? 'The task that finishes it' : 'New task'}
            bind:value={typedTitle}
            onkeydown={(e) => {
              if (e.key === 'Enter') void addTask(e)
              else if (e.key === 'Escape') (e.stopPropagation(), (adding = null))
            }}
            {@attach (node) => node.focus()}
          />
          <button type="button" disabled={editor.busy || !typedTitle.trim()} onclick={addTask}>Add</button>
          <button type="button" class="quiet" onclick={() => (adding = null)}>Cancel</button>
        </div>
      {/if}
    </div>

    <FormProblems problems={editor.problems} />

    {#if asking === 'reach' && milestone.status !== 'Reached'}
      <div class="ask" role="group" aria-label="Mark as Reached" tabindex="-1" {@attach (node) => node.focus()}>
        {#if !holding && !editor.holdingFailed}
          <p>Loading its tasks…</p>
        {:else if open > 0 && choices.length === 0}
          <p>
            “{milestone.name}” has {open} open {tasksWord(open)} and there is no other milestone to move them to. Add one,
            or take the tasks off this one, first.
          </p>
          {@render taskList()}
        {:else if open > 0}
          <p>Mark “{form.name}” as Reached? Its {open} open {tasksWord(open)} move to another milestone; done and cancelled ones stay.</p>
          <label class="prop">
            <span>Move to</span>
            <select bind:value={() => moveTo, (v) => (picked = v)}>
              {#if moveTo === null}<option value={null} disabled>Choose a milestone</option>{/if}
              {#each choices as { id, label } (id)}
                <option value={id}>{label}{id === next?.id ? ' (next)' : ''}</option>
              {/each}
            </select>
          </label>
        {:else if editor.holdingFailed}
          <p>Could not load its tasks. Any open ones would move to the next milestone. Mark “{form.name}” as Reached?</p>
        {:else}
          <p>Mark “{form.name}” as Reached? It has no open tasks.</p>
        {/if}
        <div class="row">
          {#if open > 0 && choices.length === 0}
            <button type="button" onclick={addAnother}>Add a milestone</button>
          {:else}
            <button
              type="button"
              class="primary"
              disabled={editor.busy || (!holding && !editor.holdingFailed) || (open > 0 && moveTo === null)}
              onclick={() => void reachOpenMilestone(open > 0 ? moveTo : null)}>Mark as Reached</button
            >
          {/if}
          <button type="button" onclick={() => (asking = null)}>Not yet</button>
        </div>
      </div>
    {:else if asking === 'delete'}
      <div class="ask" role="group" aria-label="Delete this milestone" tabindex="-1" {@attach (node) => node.focus()}>
        {#if holding && holding.total > 0}
          <p>
            “{milestone.name}” can’t be deleted yet: {holding.total} {tasksWord(holding.total)} still
            {holding.total === 1 ? 'points' : 'point'} at it, done and cancelled ones too. Open each to move it to
            another milestone, or to none.
          </p>
          {@render taskList()}
          <div class="row">
            <button type="button" onclick={() => (asking = null)}>Keep it</button>
          </div>
        {:else}
          <p>Delete “{milestone.name}”? This cannot be undone.</p>
          <div class="row">
            <button type="button" class="danger" disabled={editor.busy} onclick={() => void deleteOpenMilestone()}>Delete</button>
            <button type="button" onclick={() => (asking = null)}>Keep it</button>
          </div>
        {/if}
      </div>
    {/if}

    <div class="row actions">
      {#if milestone.status !== 'Reached' && finishTask}
        <button type="button" disabled={editor.busy || unsaved > 0} title={unsaved > 0 ? 'Save first' : 'Mark it Done, which reaches the milestone'} onclick={finish}>Finish “{finishTask.title}”</button>
      {:else if milestone.status !== 'Reached' && milestone.finishTaskId === null && !milestone.hiddenFinishTask}
        <button type="button" aria-expanded={asking === 'reach'} disabled={editor.busy} onclick={() => (asking = asking === 'reach' ? null : 'reach')}>Reach ✓</button>
      {/if}
      <button type="button" class="quiet danger" aria-expanded={asking === 'delete'} onclick={() => (asking = asking === 'delete' ? null : 'delete')}>Delete…</button>
      <span class="spacer"></span>
      {#if unsaved > 0}
        <button type="button" class="quiet" onclick={discardMilestone}>Discard</button>
        <button type="submit" class="primary" disabled={editor.busy}>Save</button>
      {:else}
        <button type="button" class="quiet" onclick={closeMilestone}>Close</button>
      {/if}
    </div>
  </form>
{/if}

<style>
  .pick {
    display: grid;
    gap: 0.25rem;
    padding: 0.3rem 0.5rem;
  }

  .progress {
    display: grid;
    gap: 0.35rem;
  }

  .tasks {
    display: grid;
    gap: 0.4rem;
  }

  .task-list {
    display: grid;
    max-height: 14rem;
    margin: 0;
    padding: 0;
    overflow-y: auto;
    list-style: none;
  }

  .task-list li {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    padding: 0.15rem 0;
  }

  .task-list .closed .title {
    color: var(--muted);
  }

  .task-list .title {
    flex: 1;
    min-width: 0;
    padding: 0;
    overflow-wrap: anywhere;
    text-align: left;
    background: transparent;
    border: 0;
  }

  .task-list .title:hover {
    text-decoration: underline;
  }

  .remove {
    padding: 0 0.4rem;
  }

  .tasks input {
    flex: 1;
    min-width: 0;
  }
</style>
