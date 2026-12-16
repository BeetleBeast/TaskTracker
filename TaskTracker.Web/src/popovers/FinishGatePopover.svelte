<script lang="ts">
  import { onDestroy, untrack } from 'svelte'
  import { t } from '../i18n'
  import { createMilestone } from '../api/milestones'
  import { reasonOf } from '../api/unwrap'
  import { dayLabel } from '../lib/day-picks'
  import { validateMilestone } from '../lib/forms'
  import { milestoneOptions } from '../lib/groups'
  import { moveChoices, nextMilestone } from '../lib/manage'
  import { moveTargets } from '../lib/sharing'
  import { STATUS_LABELS } from '../lib/status'
  import { data, refreshMilestones } from '../state/data.svelte'
  import { finishGate } from '../state/finish-gate.svelte'
  import { closePopover } from '../state/popover.svelte'
  import { handleApiError } from '../state/session.svelte'
  import FormProblems from './FormProblems.svelte'

  // Asked once, so it is read once: what it is about does not change while it is open.
  const asking = untrack(() => finishGate.asking)
  const allGroups = [...data.groups, ...data.archivedGroups]
  const choices = asking
    ? milestoneOptions(moveTargets(asking.milestone, moveChoices(asking.milestone, data.milestones), allGroups), allGroups)
    : []
  const next = asking ? nextMilestone(asking.milestone, data.milestones) : undefined

  let moveTo = $state<number | null>(next?.id ?? choices[0]?.id ?? null)
  let making = $state(choices.length === 0)
  let name = $state('')
  let targetDate = $state('')
  let problems = $state<string[]>([])
  let busy = $state(false)
  let answered = false


  function answer(choice: { moveTo: number } | null) {
    answered = true
    asking?.answer(choice)
    closePopover()
  }

  // Closed any other way (Escape, the close button, another window opening): the task stays open.
  onDestroy(() => {
    if (!answered) asking?.answer(null)
  })

  async function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    if (!asking || busy) return
    if (!making) {
      if (moveTo !== null) answer({ moveTo })
      return
    }
    problems = validateMilestone({ name, targetDate, groupId: asking.milestone.groupId })
    if (problems.length > 0) return
    busy = true
    try {
      const made = await createMilestone({
        name: name.trim(),
        groupId: asking.milestone.groupId,
        ...(targetDate ? { targetDate: `${targetDate}T00:00:00` } : {}),
      })
      void refreshMilestones()
      answer({ moveTo: made.id })
    } catch (e) {
      if (handleApiError(e)) return
      problems = [reasonOf(e) || t.form.addFailed.milestone]
    } finally {
      busy = false
    }
  }
</script>

{#if asking}
  <form class="manage" {onsubmit}>
    <p>
      {t.manage.finishes(asking.finish.title)} <strong>{asking.milestone.name}</strong>{t.manage.stillHas(asking.open.length)}
    </p>
    <ul class="open">
      {#each asking.open.slice(0, 12) as task (task.id)}
        <li><span class="title">{task.title}</span> <span class="note">{STATUS_LABELS[task.status]}</span></li>
      {/each}
    </ul>
    {#if asking.open.length > 12}<p class="note">{t.manage.andMore(asking.open.length - 12)}</p>{/if}

    <fieldset class="move">
      <legend>{t.manage.moveThemTo}</legend>
      {#if choices.length > 0}
        <label class="choice">
          <input type="radio" name="move-to" checked={!making} onchange={() => (making = false)} />
          <select aria-label={t.manage.milestoneToMoveTo} bind:value={moveTo} onfocus={() => (making = false)}>
            {#each choices as { id, label } (id)}
              <option value={id}>{id === next?.id ? t.manage.nextOne(label) : label}</option>
            {/each}
          </select>
        </label>
      {/if}
      <label class="choice">
        <input type="radio" name="move-to" checked={making} onchange={() => (making = true)} />
        <span>{t.manage.aNewMilestone}</span>
      </label>
      {#if making}
        <div class="new">
          <!-- svelte-ignore a11y_autofocus -->
          <input type="text" autocomplete="off" aria-label={t.manage.newMilestoneName} placeholder={t.manage.newMilestoneHint} autofocus bind:value={name} />
          <label class="date">{t.manage.targetDate} <input type="date" bind:value={targetDate} /></label>
          {#if targetDate}<span class="note">{dayLabel(targetDate)}</span>{/if}
        </div>
      {/if}
    </fieldset>

    <FormProblems {problems} />
    <div class="row actions">
      <button type="submit" class="primary" disabled={busy || (!making && moveTo === null)}>{t.manage.moveAndFinish}</button>
      <span class="spacer"></span>
      <button type="button" onclick={() => answer(null)}>{t.manage.keepOpen}</button>
    </div>
  </form>
{/if}

<style>
  .open {
    display: grid;
    gap: 0.25rem;
    margin: 0;
    padding-left: 1.25rem;
  }

  .title {
    overflow-wrap: anywhere;
  }

  .move {
    display: grid;
    gap: 0.5rem;
    margin: 0;
    padding: 0;
    border: 0;
  }

  .move legend {
    margin-bottom: 0.25rem;
    font-weight: 600;
  }

  .choice {
    display: flex;
    align-items: center;
    gap: 0.5rem;
  }

  .choice select {
    flex: 1;
    min-width: 0;
  }

  .new {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem;
    padding-left: 1.5rem;
  }

  .new input[type='text'] {
    flex: 1 1 12rem;
  }

  .date {
    display: flex;
    align-items: center;
    gap: 0.4rem;
    font-size: 0.875rem;
  }
</style>
