<script lang="ts">
  import { tick, untrack } from 'svelte'
  import type { Milestone } from '../api/types'
  import CalendarIcon from '../components/CalendarIcon.svelte'
  import { dayLabel, dayPicks } from '../lib/day-picks'
  import { groupOptions, milestoneOptions } from '../lib/groups'
  import { changedFields, milestoneFormOf, milestoneUpdate, moveChoices, nextMilestone } from '../lib/manage'
  import { data } from '../state/data.svelte'
  import { filter } from '../state/filter.svelte'
  import {
    closeMilestone,
    deleteOpenMilestone,
    discardMilestone,
    milestoneEditor as editor,
    openMilestone,
    reachOpenMilestone,
    saveMilestone,
  } from '../state/manage.svelte'
  import { drafts, openPopover, popover } from '../state/popover.svelte'
  import { goTo } from '../state/view.svelte'
  import FormProblems from './FormProblems.svelte'
  import HoldingTasks from './HoldingTasks.svelte'
  import Dropdown from './task/Dropdown.svelte'

  const picks = dayPicks(new Date())
  const milestone = $derived(editor.item)
  const form = $derived(editor.form)
  const holding = $derived(editor.holding)
  const allGroups = $derived([...data.groups, ...data.archivedGroups])
  const groupName = $derived(groupOptions(allGroups).find((g) => g.id === form?.groupId)?.label ?? '')
  const unsaved = $derived(milestone && form ? changedFields(milestoneFormOf(milestone), form).length : 0)
  /** The milestone as it will be once what is typed is saved, which reaching does first. */
  const typed = $derived(
    milestone && form ? { ...milestone, groupId: form.groupId, targetDate: milestoneUpdate(milestone, form).targetDate ?? null } : null,
  )
  /** Reached is offered only to keep a milestone that already is: Reach is what sets it. */
  const statuses = $derived<Milestone['status'][]>(
    milestone?.status === 'Reached' ? ['Planned', 'Active', 'Reached'] : ['Planned', 'Active'],
  )
  const choices = $derived(typed ? milestoneOptions(moveChoices(typed, data.milestones), allGroups) : [])
  const next = $derived(typed ? nextMilestone(typed, data.milestones) : undefined)
  const otherActive = $derived(
    form?.status === 'Active'
      ? data.milestones.find((m) => m.status === 'Active' && m.groupId === form.groupId && m.id !== milestone?.id)
      : undefined,
  )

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
{:else}
  <form class="manage" {onsubmit}>
    {#if editor.changedElsewhere}
      <p class="error" role="alert">This milestone changed elsewhere. Check and try again.</p>
    {/if}
    {#if milestone.status === 'Reached'}
      <p class="note">
        Reached{milestone.reachedAt ? ` ${dayLabel(milestone.reachedAt.slice(0, 10))}` : ''}.
        {form.status !== 'Reached' ? 'Saving takes it back and clears that date.' : ''}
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
          <button type="button" class="option" role="menuitemradio" aria-checked={form.groupId === null} onclick={() => ((editor.form!.groupId = null), close())}>No group</button>
          {#each groupOptions(data.groups) as { id, label } (id)}
            <button type="button" class="option" role="menuitemradio" aria-checked={form.groupId === id} onclick={() => ((editor.form!.groupId = id), close())}>{label}</button>
          {/each}
        {/snippet}
      </Dropdown>
      <input class="kind" type="text" autocomplete="off" maxlength="50" aria-label="Kind" placeholder="Kind, such as release" bind:value={editor.form!.kind} />
    </div>

    <fieldset class="row">
      <legend class="sr-only">Status</legend>
      {#each statuses as status (status)}
        <label class="status"><input type="radio" name="milestone-status" value={status} bind:group={editor.form!.status} /> {status}</label>
      {/each}
    </fieldset>
    {#if otherActive}
      <p class="note">
        A group has only one Active milestone, and “{otherActive.name}” is it. Reach it or set it back to Planned first.
        <button type="button" class="link" onclick={() => show(otherActive.id)}>Open it ›</button>
      </p>
    {/if}

    {#if holding}
      <div class="row">
        <span class="note">
          {#if holding.total === 0}
            No tasks aim at it.
          {:else}
            {holding.open} open · {holding.done} done{holding.total > holding.open + holding.done ? ` · ${holding.total - holding.open - holding.done} cancelled` : ''}
          {/if}
        </span>
        {#if holding.open > 0}
          <button type="button" class="link" onclick={showOnBoard}>Show on the Board ›</button>
        {/if}
      </div>
    {/if}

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
      {#if milestone.status !== 'Reached'}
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

  .kind {
    width: 12rem;
    height: 1.75rem;
    padding: 0 0.625rem;
    font-size: 0.8125rem;
    background: transparent;
    border: 1px solid var(--border);
    border-radius: 999px;
  }

  .status {
    display: flex;
    align-items: center;
    gap: 0.3rem;
    font-size: 0.875rem;
  }
</style>
