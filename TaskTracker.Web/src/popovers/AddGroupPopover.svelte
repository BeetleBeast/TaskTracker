<script lang="ts">
  import { t } from '../i18n'
  import { groupOptions } from '../lib/groups'
  import { offersPeople } from '../lib/new-people'
  import { canManage } from '../lib/sharing'
  import { data } from '../state/data.svelte'
  import { drafts, submission } from '../state/popover.svelte'
  import { session } from '../state/session.svelte'
  import { submitGroup } from '../state/submit.svelte'
  import ColorPicker from './ColorPicker.svelte'
  import FormProblems from './FormProblems.svelte'
  import NewPeople from './NewPeople.svelte'
  import Dropdown from './task/Dropdown.svelte'

  const parentName = $derived(groupOptions(data.groups.filter(canManage)).find((g) => g.id === drafts.group.parentId)?.label ?? '')

  /** For a container that is not a popover: the group is there, or the form makes way for another window. */
  let { onadded, onleave }: { onadded?: () => void; onleave?: () => void } = $props()

  async function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    if (await submitGroup()) onadded?.()
  }
</script>

<form {onsubmit}>
  <input class="big-input" type="text" autocomplete="off" aria-label={t.manage.groupName} aria-required="true" placeholder={t.manage.groupName} bind:value={drafts.group.name} />
  <ColorPicker bind:value={drafts.group.color} />
  <div class="chip-row">
    <Dropdown class="chip" filled={drafts.group.parentId !== null} title={t.manage.putInside}>
      {#snippet label()}↳ {parentName ? t.manage.inside(parentName) : t.manage.topLevel}{/snippet}
      {#snippet children(close)}
        <button type="button" class="option" role="menuitemradio" aria-checked={drafts.group.parentId === null} onclick={() => ((drafts.group.parentId = null), close())}>{t.manage.topLevel}</button>
        {#each groupOptions(data.groups.filter(canManage)) as { id, label } (id)}
          <button type="button" class="option" role="menuitemradio" aria-checked={drafts.group.parentId === id} onclick={() => ((drafts.group.parentId = id), close())}>{label}</button>
        {/each}
      {/snippet}
    </Dropdown>
    <span class="preview">
      {#if drafts.group.color}
        <span class="dot" style:background={drafts.group.color}></span> {t.manage.preview}
      {:else}
        {t.manage.colorPicked}
      {/if}
    </span>
  </div>
  {#if offersPeople(session.accountsOn, drafts.group.parentId, data.groups)}
    <NewPeople {onleave} />
  {/if}
  <FormProblems problems={submission.group.problems} />
  <div class="form-footer">
    <span><kbd>Enter</kbd> {t.form.keyAdd}</span>
    <button type="submit" class="primary" disabled={submission.group.busy}>{t.manage.addGroup}</button>
  </div>
</form>

<style>
  .preview {
    display: inline-flex;
    align-items: center;
    gap: 0.375rem;
    color: var(--muted);
    font-size: 0.8125rem;
  }
</style>
