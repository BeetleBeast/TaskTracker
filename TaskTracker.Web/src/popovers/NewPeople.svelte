<script lang="ts">
  import { onMount } from 'svelte'
  import { getUsername, searchPeople } from '../api/groups'
  import { t } from '../i18n'
  import { withPerson } from '../lib/new-people'
  import { drafts, openPopover, popover } from '../state/popover.svelte'
  import { handleApiError } from '../state/session.svelte'
  import PeopleField from './PeopleField.svelte'
  import RoleChoices from './RoleChoices.svelte'
  import Dropdown from './task/Dropdown.svelte'

  // Who to add to the group being created. They are only listed here; "Add group" adds them.

  /** Called before the form makes way for another window. */
  let { onleave }: { onleave?: () => void } = $props()

  /** Your own username: '' while you have none, null until it is known. */
  let me = $state<string | null>(null)
  let names = $state<string[]>([])
  let searched = $state('')
  let asked = ''

  const listed = $derived(new Set(drafts.group.members.map((p) => p.username.toLowerCase())))
  const found = $derived(names.filter((name) => !listed.has(name.toLowerCase())))

  onMount(() => {
    getUsername()
      .then((current) => (me = current ?? ''))
      // The field still works: the server says so if a username is missing.
      .catch((e) => handleApiError(e) || console.warn('Could not load the username.', e))
  })

  async function find(text: string) {
    asked = text.trim()
    const wanted = asked
    if (wanted.length < 2) {
      names = []
      searched = ''
      return
    }
    try {
      const people = await searchPeople(wanted)
      if (wanted !== asked) return
      names = people
      searched = wanted
    } catch (e) {
      // Nothing is said: a name written out in full can still be added.
      handleApiError(e) || console.warn('Could not search for people.', e)
    }
  }

  function add() {
    drafts.group.members = withPerson(drafts.group.members, drafts.group.username, drafts.group.coOwner)
    drafts.group.username = ''
    drafts.group.coOwner = false
  }

  // Enter puts the name on the list instead of creating the group. Picking a suggestion has taken it already.
  function onkeydown(event: KeyboardEvent) {
    if (event.key !== 'Enter' || event.defaultPrevented || event.isComposing || !(event.target instanceof HTMLInputElement)) return
    if (drafts.group.username.trim() === '') return
    event.preventDefault()
    add()
  }

  function chooseUsername() {
    const opener = popover.opener
    onleave?.()
    openPopover('username', opener)
  }
</script>

<section class="new-people" aria-label={t.manage.people}>
  <h3>{t.manage.people}</h3>
  {#if drafts.group.members.length > 0}
    <ul>
      {#each drafts.group.members as person (person.username)}
        <li>
          <span class="name">{person.username}</span>
          <span class="role">{person.coOwner ? t.manage.coOwner : t.manage.member}</span>
          <button
            type="button"
            class="link"
            aria-label={t.manage.removeNamed(person.username)}
            onclick={() => (drafts.group.members = drafts.group.members.filter((p) => p !== person))}>{t.manage.remove}</button
          >
        </li>
      {/each}
    </ul>
  {/if}
  {#if me === ''}
    <p class="note">
      {t.manage.usernameFirst}
      <button type="button" class="link" onclick={chooseUsername}>{t.manage.chooseUsername}</button>
    </p>
  {:else}
    <!-- svelte-ignore a11y_no_static_element_interactions -->
    <div class="add" {onkeydown}>
      <div class="who">
        <PeopleField bind:value={drafts.group.username} names={found} {searched} onsearch={(text) => void find(text)} />
      </div>
      <Dropdown class="role-menu" name={t.manage.roleToAdd}>
        {#snippet label()}{drafts.group.coOwner ? t.manage.coOwner : t.manage.member} <span aria-hidden="true">▾</span>{/snippet}
        {#snippet children(close)}
          <RoleChoices
            coOwner={drafts.group.coOwner}
            onpick={(wanted) => {
              drafts.group.coOwner = wanted
              close()
            }}
          />
        {/snippet}
      </Dropdown>
      <button type="button" class="submit" disabled={!drafts.group.username.trim()} onclick={add}>{t.manage.add}</button>
    </div>
  {/if}
</section>

<style>
  .new-people {
    display: grid;
    gap: 0.5rem;
    margin-bottom: 0.75rem;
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

  li {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem;
    min-height: 2rem;
  }

  .name {
    flex: 1;
    min-width: 0;
    overflow-wrap: anywhere;
  }

  .role,
  .note {
    color: var(--muted);
  }

  /* As in the People of a group's window: the field, then the role and Add level with it. */
  .add {
    display: flex;
    align-items: flex-start;
    gap: 0.5rem;
  }

  .who {
    flex: 1;
    min-width: 0;
  }

  .new-people :global(.role-menu) {
    height: 2rem;
    padding: 0 0.625rem;
    color: var(--muted);
    background: transparent;
    border: 1px solid var(--border);
    border-radius: 999px;
    font-size: 0.8125rem;
    white-space: nowrap;
  }

  .submit {
    height: 2rem;
    padding: 0 0.875rem;
    border-radius: 999px;
    font-size: 0.8125rem;
  }
</style>
