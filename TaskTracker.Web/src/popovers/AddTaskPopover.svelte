<script lang="ts">
  import { t } from '../i18n'
  import { OPEN_STATUSES } from '../api/types'
  import CalendarIcon from '../components/CalendarIcon.svelte'
  import StatusGlyph from '../components/StatusGlyph.svelte'
  import { dayLabel, dayPicks } from '../lib/day-picks'
  import { groupOptions, milestoneOptions } from '../lib/groups'
  import { PRIORITY_BANDS, priorityLabel } from '../lib/priority'
  import { groupsForNew, newTask, offeredMilestones } from '../lib/sharing'
  import { STATUS_LABELS } from '../lib/status'
  import { emptyForm } from '../lib/task-edit'
  import { data } from '../state/data.svelte'
  import { drafts, submission } from '../state/popover.svelte'
  import { submitTask, type AddMode } from '../state/submit.svelte'
  import FormProblems from './FormProblems.svelte'
  import GroupChecks from './GroupChecks.svelte'
  import Dropdown from './task/Dropdown.svelte'
  import MoreFields from './task/MoreFields.svelte'

  // Quick add: a title, and chips for the rest. Enter adds.

  const form = $derived(drafts.task)
  const blank = emptyForm()
  // Only read when it opens: typing must not open or close the extra fields.
  let more = $state(
    (['scheduledDate', 'tags', 'assignee', 'progress', 'progressTarget', 'progressUnit'] as const).some(
      (key) => drafts.task[key] !== blank[key],
    ) ||
      drafts.task.repeat.mode !== 'never' ||
      drafts.task.reminders.length > 0 ||
      drafts.task.blockedBy.length > 0,
  )
  let title: HTMLInputElement

  const picks = dayPicks(new Date())
  const groupNames = $derived(
    groupOptions(data.groups)
      .filter((g) => form.groupIds.includes(g.id))
      .map((g) => g.label)
      .join(', '),
  )
  const milestones = $derived(
    milestoneOptions(offeredMilestones(newTask(form.groupIds, data.groups), data.milestones, data.groups), data.groups),
  )
  // Named from all of them, so that one the groups no longer fit still shows as chosen.
  const milestoneName = $derived(milestoneOptions(data.milestones, data.groups).find((m) => m.id === form.milestoneId)?.label ?? '')

  async function add(mode: AddMode) {
    await submitTask(undefined, mode)
    if (mode === 'another') title?.focus()
  }

  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    void add('close')
  }

  // Enter adds; Shift+Enter adds and starts the next; Ctrl+Enter adds and opens it. In the
  // description Enter is a new line, so only Ctrl+Enter adds there.
  function onkeydown(event: KeyboardEvent) {
    if (event.key !== 'Enter' || event.isComposing || event.defaultPrevented) return
    const target = event.target as HTMLElement
    const ctrl = event.ctrlKey || event.metaKey
    if (target instanceof HTMLButtonElement) return
    if (target instanceof HTMLTextAreaElement && !ctrl) return
    event.preventDefault()
    void add(ctrl ? 'open' : event.shiftKey ? 'another' : 'close')
  }
</script>

<!-- svelte-ignore a11y_no_noninteractive_element_interactions -->
<form class="quick" {onsubmit} {onkeydown}>
  <input
    class="title"
    type="text"
    autocomplete="off"
    aria-label={t.form.title}
    aria-required="true"
    placeholder={t.form.whatNeeds}
    bind:this={title}
    bind:value={drafts.task.title}
  />
  <textarea class="description" rows="2" aria-label={t.form.description} placeholder={t.form.addDescription} bind:value={drafts.task.description}></textarea>

  <div class="chips" role="group" aria-label={t.form.details}>
    <Dropdown class="chip" filled title={t.tasks.facts.status}>
      {#snippet label()}<StatusGlyph status={form.status} size={14} /> {STATUS_LABELS[form.status]}{/snippet}
      {#snippet children(close)}
        {#each OPEN_STATUSES as status (status)}
          <button type="button" class="option" role="menuitemradio" aria-checked={form.status === status} onclick={() => ((drafts.task.status = status), close())}>
            {STATUS_LABELS[status]}
          </button>
        {/each}
      {/snippet}
    </Dropdown>

    <Dropdown class="chip" filled={form.dueDate !== ''} title={t.form.dueDate}>
      {#snippet label()}<CalendarIcon /> {form.dueDate ? `${dayLabel(form.dueDate)}${form.dueTime ? ` ${form.dueTime}` : ''}` : t.tasks.facts.due}{/snippet}
      {#snippet children(close)}
        {#each picks as pick (pick.label)}
          <button type="button" class="option" role="menuitemradio" aria-checked={form.dueDate === pick.date} onclick={() => ((drafts.task.dueDate = pick.date), close())}>
            {pick.label} <span class="hint">{dayLabel(pick.date)}</span>
          </button>
        {/each}
        <label class="pick">{t.form.pickDate} <input type="date" bind:value={drafts.task.dueDate} /></label>
        <label class="pick">{t.form.time} <input type="time" disabled={form.dueDate === ''} bind:value={drafts.task.dueTime} /></label>
        {#if form.dueDate}
          <button type="button" class="option" onclick={() => ((drafts.task.dueDate = ''), (drafts.task.dueTime = ''), close())}>{t.form.noDate}</button>
        {/if}
      {/snippet}
    </Dropdown>

    <Dropdown class="chip" filled={form.groupIds.length > 0} title={t.tasks.facts.groups}>
      {#snippet label()}<span class="cut">{groupNames || t.form.group}</span>{/snippet}
      {#snippet children()}<GroupChecks bind:selected={drafts.task.groupIds} offered={groupsForNew(form.groupIds, data.groups)} />{/snippet}
    </Dropdown>

    <Dropdown class="chip" filled={form.priority !== ''} title={t.tasks.facts.priority}>
      {#snippet label()}⚑ {form.priority ? priorityLabel(Number(form.priority)) : t.tasks.facts.priority}{/snippet}
      {#snippet children(close)}
        {#each PRIORITY_BANDS as { label, values } (label)}
          <div class="band" role="group" aria-label={label}>
            <span class="band-label" aria-hidden="true">{label}</span>
            {#each values as n (n)}
              <button type="button" class="option" role="menuitemradio" aria-label={priorityLabel(n)} aria-checked={form.priority === String(n)} onclick={() => ((drafts.task.priority = String(n)), close())}>{n}</button>
            {/each}
          </div>
        {/each}
        <button type="button" class="option" onclick={() => ((drafts.task.priority = ''), close())}>{t.tasks.menu.none}</button>
      {/snippet}
    </Dropdown>

    <Dropdown class="chip" filled={form.milestoneId !== null} title={t.tasks.facts.milestone}>
      {#snippet label()}◇ <span class="cut">{milestoneName || t.tasks.facts.milestone}</span>{/snippet}
      {#snippet children(close)}
        {#if milestones.length === 0}<p class="none">{t.form.noMilestones}</p>{/if}
        {#each milestones as { id, label } (id)}
          <button type="button" class="option" role="menuitemradio" aria-checked={form.milestoneId === id} onclick={() => ((drafts.task.milestoneId = id), close())}>{label}</button>
        {/each}
        {#if form.milestoneId !== null}
          <button type="button" class="option" onclick={() => ((drafts.task.milestoneId = null), close())}>{t.form.noMilestone}</button>
        {/if}
      {/snippet}
    </Dropdown>

    <button type="button" class="chip add" aria-expanded={more} onclick={() => (more = !more)}>{more ? t.form.less : t.form.more}</button>
  </div>

  {#if form.status === 'Waiting'}
    <div class="more">
      <label class="prop"><span>{t.tasks.facts.waitingOn}</span><input type="text" autocomplete="off" maxlength="200" bind:value={drafts.task.waitingOn} /></label>
      <label class="prop"><span>{t.tasks.facts.chaseUp}</span><input type="date" bind:value={drafts.task.followUpDate} /></label>
    </div>
  {/if}
  {#if more}
    <div class="more">
      <MoreFields bind:form={drafts.task} />
    </div>
  {/if}

  <FormProblems problems={submission.task.problems} />
  <div class="footer">
    <span class="keys"><kbd>Enter</kbd> {t.form.keyAdd} <kbd>⇧ Enter</kbd> {t.form.keyAnother} <kbd>Ctrl Enter</kbd> {t.form.keyOpen}</span>
    <button type="submit" class="primary" disabled={submission.task.busy}>{t.form.addTask}</button>
  </div>
</form>

<style>
  .quick {
    gap: 0.625rem;
  }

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

  .description {
    resize: vertical;
    color: var(--fg);
  }

  .title:hover,
  .description:hover,
  .title:focus,
  .description:focus {
    border-color: var(--border);
  }

  .chips {
    display: flex;
    flex-wrap: wrap;
    gap: 0.375rem;
  }

  .chips :global(.chip) {
    display: inline-flex;
    align-items: center;
    gap: 0.3rem;
    max-width: 14rem;
    height: 1.75rem;
    padding: 0 0.625rem;
    font-size: 0.8125rem;
    color: var(--muted);
    background: transparent;
    border: 1px solid var(--border);
    border-radius: 999px;
    white-space: nowrap;
  }

  .chips :global(.chip.filled) {
    color: var(--fg);
    background: var(--bg);
  }

  .chips :global(.chip[aria-expanded='true']) {
    box-shadow: 0 0 0 2px var(--accent);
  }

  .chips .add {
    border-style: dashed;
  }

  .cut {
    overflow: hidden;
    text-overflow: ellipsis;
  }

  .more {
    display: grid;
    gap: 0.375rem;
    padding-top: 0.5rem;
    border-top: 1px solid var(--border);
  }

  /* One row per band: its name, then its numbers, most important first. */
  .band {
    display: grid;
    grid-template-columns: 4.25rem repeat(4, 2.25rem);
    align-items: center;
  }

  .band-label {
    padding-left: 0.5rem;
    font-size: 0.75rem;
    color: var(--muted);
  }

  .band :global(.option) {
    justify-content: center;
  }

  .pick {
    display: grid;
    gap: 0.25rem;
    padding: 0.3rem 0.5rem;
  }

  .none {
    margin: 0.3rem 0.5rem;
    color: var(--muted);
  }

  .footer {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: space-between;
    gap: 0.5rem;
    padding-top: 0.625rem;
    border-top: 1px solid var(--border);
  }

  .keys {
    color: var(--muted);
    font-size: 0.75rem;
  }

  kbd {
    margin-left: 0.375rem;
    padding: 0 0.3rem;
    font: inherit;
    font-size: 0.6875rem;
    border: 1px solid var(--border);
    border-radius: 0.25rem;
  }

  kbd:first-child {
    margin-left: 0;
  }

  .primary {
    font-weight: 600;
    color: var(--bg);
    background: var(--accent);
    border-color: var(--accent);
  }
</style>
