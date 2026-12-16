<script lang="ts">
  import CalendarIcon from '../components/CalendarIcon.svelte'
  import { t } from '../i18n'
  import { dayLabel, dayPicks } from '../lib/day-picks'
  import { groupOptions } from '../lib/groups'
  import { canManage } from '../lib/sharing'
  import { data } from '../state/data.svelte'
  import { drafts, submission } from '../state/popover.svelte'
  import { submitMilestone } from '../state/submit.svelte'
  import FormProblems from './FormProblems.svelte'
  import Dropdown from './task/Dropdown.svelte'

  const picks = dayPicks(new Date())
  const groupName = $derived(groupOptions(data.groups.filter(canManage)).find((g) => g.id === drafts.milestone.groupId)?.label ?? '')

  /** For a container that is not a popover: the milestone is there. */
  let { onadded }: { onadded?: () => void } = $props()

  async function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    if (await submitMilestone()) onadded?.()
  }
</script>

<form {onsubmit}>
  <input class="big-input" type="text" autocomplete="off" aria-label={t.manage.milestoneName} aria-required="true" placeholder={t.manage.milestoneNameHint} bind:value={drafts.milestone.name} />
  <div class="chip-row">
    <Dropdown class="chip" filled={drafts.milestone.targetDate !== ''} title={t.manage.targetDate}>
      {#snippet label()}<CalendarIcon /> {drafts.milestone.targetDate ? dayLabel(drafts.milestone.targetDate) : t.manage.targetDate}{/snippet}
      {#snippet children(close)}
        {#each picks as pick (pick.label)}
          <button type="button" class="option" role="menuitemradio" aria-checked={drafts.milestone.targetDate === pick.date} onclick={() => ((drafts.milestone.targetDate = pick.date), close())}>
            {pick.label} <span class="hint">{dayLabel(pick.date)}</span>
          </button>
        {/each}
        <label class="pick">{t.form.pickDate} <input type="date" bind:value={drafts.milestone.targetDate} /></label>
        {#if drafts.milestone.targetDate}
          <button type="button" class="option" onclick={() => ((drafts.milestone.targetDate = ''), close())}>{t.form.noDate}</button>
        {/if}
      {/snippet}
    </Dropdown>
    <Dropdown class="chip" filled={drafts.milestone.groupId !== null} title={t.manage.group}>
      {#snippet label()}<span aria-hidden="true">◼</span> {groupName || t.manage.group}{/snippet}
      {#snippet children(close)}
        <button type="button" class="option" role="menuitemradio" aria-checked={drafts.milestone.groupId === null} onclick={() => ((drafts.milestone.groupId = null), close())}>{t.manage.noGroup}</button>
        {#each groupOptions(data.groups.filter(canManage)) as { id, label } (id)}
          <button type="button" class="option" role="menuitemradio" aria-checked={drafts.milestone.groupId === id} onclick={() => ((drafts.milestone.groupId = id), close())}>{label}</button>
        {/each}
      {/snippet}
    </Dropdown>
  </div>
  <p class="hint">{t.manage.milestoneHint}</p>
  <FormProblems problems={submission.milestone.problems} />
  <div class="form-footer">
    <span><kbd>Enter</kbd> {t.form.keyAdd}</span>
    <button type="submit" class="primary" disabled={submission.milestone.busy}>{t.manage.addMilestone}</button>
  </div>
</form>

<style>
  .hint {
    margin: 0;
    color: var(--muted);
    font-size: 0.8125rem;
  }

  .pick {
    display: grid;
    gap: 0.25rem;
    padding: 0.3rem 0.5rem;
  }
</style>
