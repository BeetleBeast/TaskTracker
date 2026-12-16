<script lang="ts">
  import { untrack } from 'svelte'
  import { t } from '../i18n'
  import type { Group } from '../api/types'
  import { data } from '../state/data.svelte'
  import { openPopover, popover } from '../state/popover.svelte'
  import {
    addMember,
    findPeople,
    handOverTo,
    leaveProject,
    openSharing,
    peopleSearch,
    removePerson,
    sharing,
  } from '../state/sharing.svelte'
  import PeopleField from './PeopleField.svelte'
  import RoleChoices from './RoleChoices.svelte'
  import Dropdown from './task/Dropdown.svelte'

  // Who is in a shared group, and what you may do about it.

  let { group }: { group: Group } = $props()

  const role = $derived(group.shared?.role ?? 'owner')
  const people = $derived(sharing.groupId === group.id ? sharing.people : null)
  /** A subgroup of a project has the project's people, who are added and removed there. */
  const inside = $derived(!!group.shared && data.groups.some((g) => g.id === group.parentId && g.shared))
  const manages = $derived(!inside && role !== 'member')

  let username = $state('')
  let coOwner = $state(false)
  /** What is about to happen and has to be confirmed. */
  let asking = $state<{ what: 'leave' } | { what: 'hand'; id: string; name: string } | null>(null)

  $effect(() => {
    const id = group.id
    untrack(() => {
      asking = null
      username = ''
      coOwner = false
      void openSharing(id)
    })
  })

  const nameOf = (person: { username?: string | null }) => person.username ?? t.manage.noUsername

  async function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    if (!username.trim()) return
    if (await addMember(username, coOwner)) {
      username = ''
      coOwner = false
    }
  }

  function confirm() {
    const wanted = asking
    asking = null
    if (wanted?.what === 'leave') void leaveProject()
    else if (wanted?.what === 'hand') void handOverTo(wanted.id)
  }
</script>

<section class="sharing" aria-label={t.manage.people}>
  <h3>{t.manage.people}</h3>
  {#if inside}
    <p class="note">{t.manage.sharedWithProject}</p>
  {/if}
  {#if people}
    <ul>
      <li>
        <span class="name">{people.owner.username === sharing.me ? t.manage.you(nameOf(people.owner)) : nameOf(people.owner)}</span>
        <span class="role">{t.manage.owner}</span>
      </li>
      {#each people.members as member (member.id)}
        {@const you = member.username === sharing.me}
        <li>
          <span class="name">{you ? t.manage.you(nameOf(member)) : nameOf(member)}</span>
          {#if manages && role === 'owner'}
            <Dropdown class="role-menu" name={t.manage.roleOf(nameOf(member))} disabled={sharing.busy}>
              {#snippet label()}{member.coOwner ? t.manage.coOwner : t.manage.member} <span aria-hidden="true">▾</span>{/snippet}
              {#snippet children(close)}
                <RoleChoices
                  coOwner={member.coOwner}
                  onpick={(wanted) => {
                    close()
                    if (wanted !== member.coOwner) void addMember(member.username ?? '', wanted)
                  }}
                  onhand={() => {
                    close()
                    asking = { what: 'hand', id: member.id, name: nameOf(member) }
                  }}
                  onremove={() => {
                    close()
                    void removePerson(member.id)
                  }}
                />
              {/snippet}
            </Dropdown>
          {:else}
            <span class="role">{member.coOwner ? t.manage.coOwner : t.manage.member}</span>
            {#if manages && !you && !member.coOwner}
              <button type="button" class="link" aria-label={t.manage.removeNamed(nameOf(member))} disabled={sharing.busy} onclick={() => void removePerson(member.id)}>{t.manage.remove}</button>
            {/if}
          {/if}
        </li>
      {/each}
    </ul>
  {:else if !sharing.problem}
    <p class="note">{t.form.loading}</p>
  {/if}

  {#if manages}
    {#if people && !sharing.me}
      <p class="note">
        {t.manage.usernameFirst}
        <button type="button" class="link" onclick={() => openPopover('username', popover.opener)}>{t.manage.chooseUsername}</button>
      </p>
    {:else}
      <form class="add" {onsubmit}>
        <div class="who">
          <PeopleField bind:value={username} names={peopleSearch.names} searched={peopleSearch.searched} onsearch={(text) => void findPeople(text)} />
        </div>
        {#if role === 'owner'}
          <Dropdown class="role-menu" name={t.manage.roleToAdd}>
            {#snippet label()}{coOwner ? t.manage.coOwner : t.manage.member} <span aria-hidden="true">▾</span>{/snippet}
            {#snippet children(close)}
              <RoleChoices
                {coOwner}
                onpick={(wanted) => {
                  coOwner = wanted
                  close()
                }}
              />
            {/snippet}
          </Dropdown>
        {/if}
        <button type="submit" class="submit" disabled={sharing.busy || !username.trim()}>{t.manage.add}</button>
      </form>
    {/if}
  {/if}

  {#if asking}
    <div class="ask" role="group" aria-label={t.manage.confirm} tabindex="-1" {@attach (node) => node.focus()}>
      {#if asking.what === 'leave'}
        <p>{t.manage.confirmLeave(group.name)}</p>
      {:else}
        <p>{t.manage.confirmHand(asking.name, group.name)}</p>
      {/if}
      <div class="row">
        <button type="button" class="danger" disabled={sharing.busy} onclick={confirm}>{asking.what === 'leave' ? t.manage.leave : t.manage.makeOwner}</button>
        <button type="button" onclick={() => (asking = null)}>{t.manage.notNow}</button>
      </div>
    </div>
  {/if}

  {#if !inside && role !== 'owner'}
    <button type="button" class="link leave" disabled={sharing.busy} onclick={() => (asking = { what: 'leave' })}>{t.manage.leaveProject}</button>
  {/if}
  {#if sharing.problem}<p class="error" role="alert">{sharing.problem}</p>{/if}
</section>

<style>
  .sharing {
    display: grid;
    gap: 0.5rem;
    padding-top: 0.75rem;
    border-top: 1px solid var(--border);
    font-size: 0.875rem;
  }

  h3 {
    margin: 0;
    font-size: 0.75rem;
    font-weight: 600;
    letter-spacing: 0.04em;
    text-transform: uppercase;
    color: var(--muted);
  }

  p {
    margin: 0;
  }

  ul {
    display: grid;
    gap: 0.375rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  li,
  .row {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem;
  }

  li {
    min-height: 2rem;
  }

  /* The name takes the room, so every person's role stands in one column at the right. */
  .name {
    flex: 1;
    min-width: 0;
    overflow-wrap: anywhere;
  }

  .role,
  .note {
    color: var(--muted);
  }

  .sharing :global(.role-menu) {
    height: 2rem;
    padding: 0 0.625rem;
    color: var(--muted);
    background: transparent;
    border: 1px solid var(--border);
    border-radius: 999px;
    font-size: 0.8125rem;
    white-space: nowrap;
  }

  .sharing :global(.role-menu[aria-expanded='true']) {
    box-shadow: 0 0 0 2px var(--accent);
  }

  /* The field with its suggestions on the left; the role and Add stay level with the field. */
  .add {
    display: flex;
    align-items: flex-start;
    gap: 0.5rem;
  }

  .who {
    flex: 1;
    min-width: 0;
  }

  .submit {
    height: 2rem;
    padding: 0 0.875rem;
    border-radius: 999px;
    font-size: 0.8125rem;
  }

  .ask {
    display: grid;
    gap: 0.5rem;
    padding: 0.5rem 0.625rem;
    border: 1px solid var(--border);
    border-radius: 0.4rem;
  }

  .leave {
    justify-self: start;
  }
</style>
