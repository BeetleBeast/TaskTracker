<script lang="ts">
  import { tick, untrack } from 'svelte'
  import { t } from '../i18n'
  import { list } from '../i18n/format'
  import { changedFields, groupBlockers, groupFormOf, parentChoices } from '../lib/manage'
  import { canManage, parentsFor, projectOf } from '../lib/sharing'
  import { data } from '../state/data.svelte'
  import { filter } from '../state/filter.svelte'
  import {
    closeGroup,
    deleteOpenGroup,
    discardGroup,
    groupEditor as editor,
    openGroup,
    openMilestone,
    saveGroup,
    setGroupArchived,
  } from '../state/manage.svelte'
  import { popover } from '../state/popover.svelte'
  import { session } from '../state/session.svelte'
  import { goTo } from '../state/view.svelte'
  import ColorPicker from './ColorPicker.svelte'
  import FormProblems from './FormProblems.svelte'
  import HoldingTasks from './HoldingTasks.svelte'
  import Sharing from './Sharing.svelte'
  import Dropdown from './task/Dropdown.svelte'

  const group = $derived(editor.item)
  const all = $derived([...data.groups, ...data.archivedGroups])
  /** The group as it was last read: sharing changes it while this window is open. */
  const live = $derived(group ? (all.find((g) => g.id === group.id) ?? group) : null)
  const shared = $derived(live?.shared)
  /** A co-owner renames and recolours the shared group itself, but neither moves nor deletes it. */
  const fixed = $derived(!!live && shared?.role === 'coOwner' && projectOf(live, all).id === live.id)
  const parents = $derived(live ? parentsFor(live, parentChoices(live, all), all) : [])
  const parentName = $derived(parents.find((p) => p.id === editor.form?.parentId)?.label ?? '')
  const subgroups = $derived(all.filter((g) => g.parentId === group?.id))
  const milestones = $derived(data.milestones.filter((m) => m.groupId === group?.id))
  const blockers = $derived(group ? groupBlockers(group, all, data.milestones) : [])
  const unsaved = $derived(group && editor.form ? changedFields(groupFormOf(group), editor.form).length : 0)

  let askingDelete = $state(false)
  /** Save sits below People, outside the form it submits. */
  const formId = $props.id()

  $effect(() => {
    void editor.id
    untrack(() => (askingDelete = false))
  })


  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    void saveGroup()
  }

  /** Opens a subgroup or milestone of this group in the same place; what is typed here is kept. */
  async function show(open: Promise<void>) {
    await tick()
    // The button that was pressed is gone, and the focus with it.
    document.querySelector<HTMLElement>('.popover')?.focus()
    await open
  }

  function showOnBoard() {
    if (!group) return
    filter.groupIds = [group.id]
    goTo('board')
    closeGroup()
  }
</script>

{#if !group || !editor.form}
  {#if editor.loading}<p>{t.form.loading}</p>{/if}
  <FormProblems problems={editor.problems} />
{:else if !canManage(live ?? undefined)}
  <div class="manage">
    <h3 class="title">{group.name}</h3>
    {#if group.description}<p>{group.description}</p>{/if}
    <p class="note">{t.manage.sharedBy(shared?.ownerName)}</p>
    {#if session.accountsOn && live}<Sharing group={live} />{/if}
    <div class="row actions">
      <button type="button" class="link" onclick={showOnBoard}>{t.manage.showOnBoard}</button>
      <span class="spacer"></span>
      <button type="button" class="quiet" onclick={closeGroup}>{t.common.close}</button>
    </div>
  </div>
{:else}
  <div class="manage editing">
    <form id={formId} {onsubmit}>
      {#if editor.changedElsewhere}
        <p class="error" role="alert">{t.manage.groupChanged}</p>
      {/if}
      {#if group.archived}
        <p class="note">{t.manage.archivedNote}</p>
      {/if}
      <input class="big-input" type="text" autocomplete="off" aria-label={t.manage.groupName} aria-required="true" bind:value={editor.form.name} />
      <textarea rows="2" maxlength="500" aria-label={t.manage.description} placeholder={t.manage.groupFor} bind:value={editor.form.description}></textarea>
      <ColorPicker bind:value={editor.form.color} except={group.id} />
      {#if shared && shared.role !== 'owner'}<p class="note">{t.manage.sharedBy(shared.ownerName)}</p>{/if}
      {#if !fixed}
      <div class="chip-row">
        <Dropdown class="chip" filled={editor.form.parentId !== null} title={t.manage.putInside}>
          {#snippet label()}↳ {parentName ? t.manage.inside(parentName) : t.manage.topLevel}{/snippet}
          {#snippet children(close)}
            {#if shared?.role !== 'coOwner'}
              <button type="button" class="option" role="menuitemradio" aria-checked={editor.form?.parentId === null} onclick={() => ((editor.form!.parentId = null), close())}>{t.manage.topLevel}</button>
            {/if}
            {#each parents as { id, label } (id)}
              <button type="button" class="option" role="menuitemradio" aria-checked={editor.form?.parentId === id} onclick={() => ((editor.form!.parentId = id), close())}>{label}</button>
            {/each}
          {/snippet}
        </Dropdown>
      </div>
      {/if}

      <FormProblems problems={editor.problems} />
    </form>

    <!-- Outside the group's form: adding a person is its own. -->
    {#if session.accountsOn && live}<Sharing group={live} />{/if}

    {#if askingDelete}
      <div class="ask" role="group" aria-label={t.manage.deleteGroup} tabindex="-1" {@attach (node) => node.focus()}>
        {#if blockers.length === 0}
          <p>{t.manage.confirmDelete(group.name)}</p>
          <div class="row">
            <button type="button" class="danger" disabled={editor.busy} onclick={() => void deleteOpenGroup()}>{t.common.delete}</button>
            <button type="button" onclick={() => (askingDelete = false)}>{t.manage.keepIt}</button>
          </div>
        {:else}
          <p>
            {(group.archived ? t.manage.cantDeleteGroup : t.manage.cantDeleteGroupArchive)(group.name, list(blockers))}
          </p>
          {#if subgroups.length > 0 || milestones.length > 0}
            <ul class="holding">
              {#each subgroups as sub (sub.id)}
                <li><button type="button" onclick={() => show(openGroup(sub.id, popover.opener))}><span>{sub.name}</span> <span>{t.manage.subgroup}</span></button></li>
              {/each}
              {#each milestones as milestone (milestone.id)}
                <li><button type="button" onclick={() => show(openMilestone(milestone.id, popover.opener))}><span>{milestone.name}</span> <span>{t.manage.milestone}</span></button></li>
              {/each}
            </ul>
          {/if}
          {#if group.taskCount > 0}
            {#if group.archived}
              <p class="note">{t.manage.unarchiveFirst}</p>
            {:else}
              <p class="note">{t.manage.openToTakeOut}</p>
            {/if}
            {#if editor.holdingFailed}
              <p class="error" role="alert">{t.manage.tasksUnread}</p>
            {:else if editor.holding}
              <HoldingTasks tasks={editor.holding.tasks} total={editor.holding.total} />
            {:else}
              <p class="note">{t.manage.tasksLoading}</p>
            {/if}
          {/if}
          <div class="row">
            {#if !group.archived}
              <button type="button" disabled={editor.busy} onclick={() => void setGroupArchived(true)}>{t.manage.archiveInstead}</button>
              {#if group.taskCount > 0}
                <button type="button" class="link" onclick={showOnBoard}>{t.manage.showOnBoard}</button>
              {/if}
            {/if}
            <button type="button" onclick={() => (askingDelete = false)}>{t.manage.keepIt}</button>
          </div>
        {/if}
      </div>
    {/if}

    <div class="row actions">
      <button type="button" disabled={editor.busy} onclick={() => void setGroupArchived(!group.archived)}>
        {group.archived ? t.manage.unarchive : t.manage.archive}
      </button>
      {#if !fixed}
        <button type="button" class="quiet danger" aria-expanded={askingDelete} onclick={() => (askingDelete = !askingDelete)}>{t.tasks.menu.deleteMore}</button>
      {/if}
      <span class="spacer"></span>
      {#if unsaved > 0}
        <button type="button" class="quiet" onclick={discardGroup}>{t.form.discard}</button>
        <button type="submit" form={formId} class="primary" disabled={editor.busy}>{t.common.save}</button>
      {:else}
        <button type="button" class="quiet" onclick={closeGroup}>{t.common.close}</button>
      {/if}
    </div>
  </div>
{/if}

<style>
  /* The fields, People and the buttons, in that order. */
  .editing {
    display: grid;
    gap: 0.75rem;
  }
</style>
