<script lang="ts">
  import { untrack } from 'svelte'
  import type { Group } from '../api/types'
  import { data } from '../state/data.svelte'
  import { openPopover, popover } from '../state/popover.svelte'
  import { addMember, handOverTo, leaveProject, openSharing, removePerson, sharing } from '../state/sharing.svelte'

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
      void openSharing(id)
    })
  })

  const nameOf = (person: { username?: string | null }) => person.username ?? 'someone without a username'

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

<section class="sharing" aria-label="People">
  <h3>People</h3>
  {#if inside}
    <p class="note">Shared with the project it is in.</p>
  {/if}
  {#if people}
    <ul>
      <li>
        <span class="name">{nameOf(people.owner)}{people.owner.username === sharing.me ? ' (you)' : ''}</span>
        <span class="role">Owner</span>
      </li>
      {#each people.members as member (member.id)}
        {@const you = member.username === sharing.me}
        <li>
          <span class="name">{nameOf(member)}{you ? ' (you)' : ''}</span>
          <span class="role">{member.coOwner ? 'Co-owner' : 'Member'}</span>
          {#if manages && role === 'owner'}
            <button type="button" class="link" disabled={sharing.busy} onclick={() => void addMember(member.username ?? '', !member.coOwner)}>
              {member.coOwner ? 'Make member' : 'Make co-owner'}
            </button>
            <button type="button" class="link" disabled={sharing.busy} onclick={() => (asking = { what: 'hand', id: member.id, name: nameOf(member) })}>Make owner</button>
          {/if}
          {#if manages && !you && (role === 'owner' || !member.coOwner)}
            <button type="button" class="link" disabled={sharing.busy} onclick={() => void removePerson(member.id)}>Remove</button>
          {/if}
        </li>
      {/each}
    </ul>
  {:else if !sharing.problem}
    <p class="note">Loading…</p>
  {/if}

  {#if manages}
    {#if people && !sharing.me}
      <p class="note">
        Choose a username before you share: it is what others see.
        <button type="button" class="link" onclick={() => openPopover('username', popover.opener)}>Choose a username</button>
      </p>
    {:else}
      <form {onsubmit}>
        <input type="text" autocomplete="off" autocapitalize="off" spellcheck="false" maxlength="30" placeholder="Their username" aria-label="Username of the person to add" bind:value={username} />
        {#if role === 'owner'}
          <label class="check"><input type="checkbox" bind:checked={coOwner} /> Co-owner</label>
        {/if}
        <button type="submit" disabled={sharing.busy || !username.trim()}>Add</button>
      </form>
    {/if}
  {/if}

  {#if asking}
    <div class="ask" role="group" aria-label="Confirm" tabindex="-1" {@attach (node) => node.focus()}>
      {#if asking.what === 'leave'}
        <p>Leave “{group.name}”? Its tasks stay with the project; your own groups and tasks stay yours.</p>
      {:else}
        <p>
          Make {asking.name} the owner of “{group.name}”? You stay on as co-owner. Connections to your other groups,
          tasks and milestones are cut.
        </p>
      {/if}
      <div class="row">
        <button type="button" class="danger" disabled={sharing.busy} onclick={confirm}>{asking.what === 'leave' ? 'Leave' : 'Make owner'}</button>
        <button type="button" onclick={() => (asking = null)}>Not now</button>
      </div>
    </div>
  {/if}

  {#if !inside && role !== 'owner'}
    <button type="button" class="link leave" disabled={sharing.busy} onclick={() => (asking = { what: 'leave' })}>Leave this project</button>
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
  form,
  .row {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem;
  }

  .name {
    min-width: 0;
    overflow-wrap: anywhere;
  }

  .role,
  .note {
    color: var(--muted);
  }

  .role {
    margin-right: auto;
  }

  form input[type='text'] {
    flex: 1 1 10rem;
    min-width: 0;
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
