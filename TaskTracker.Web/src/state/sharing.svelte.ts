import { api } from '../api/client'
import { findCandidates, getUsername, handOver, listMembers, removeMember, setMember, type Members } from '../api/groups'
import { t } from '../i18n'
import { reasonOf } from '../api/unwrap'
import { data, loadReference } from './data.svelte'
import { discardGroup, forgetGroup } from './manage.svelte'
import { handleApiError } from './session.svelte'
import { statusNotice } from './status-changes.svelte'

/* Who is in the group that is open in its window, and what is done about it. */

export const sharing = $state({
  groupId: null as number | null,
  people: null as Members | null,
  /** Your own username; '' while you have none. */
  me: '',
  busy: false,
  problem: '',
})

/** Who was found to add: the answer to `searched`, while `text` is what was last asked about. */
export const peopleSearch = $state({ text: '', names: [] as string[], searched: '' })

const noSearch = () => Object.assign(peopleSearch, { text: '', names: [], searched: '' })

export async function findPeople(text: string, client = api): Promise<void> {
  const groupId = sharing.groupId
  const wanted = text.trim()
  if (groupId === null || wanted.length < 2) return void noSearch()
  peopleSearch.text = wanted
  const stale = () => peopleSearch.text !== wanted || sharing.groupId !== groupId
  try {
    const names = await findCandidates(groupId, wanted, client)
    if (!stale()) Object.assign(peopleSearch, { names, searched: wanted })
  } catch (e) {
    // Nothing is said: a name written out in full can still be added.
    if (handleApiError(e) || stale()) return
    console.error('Could not search for people.', e)
    noSearch()
  }
}

const everyGroup = () => [...data.groups, ...data.archivedGroups]

/** Reads the groups, milestones and tasks again, and lets go of any group that is gone. */
export async function reloadShared(client = api): Promise<void> {
  const before = everyGroup().map((g) => g.id)
  await loadReference(client)
  const now = new Set(everyGroup().map((g) => g.id))
  for (const id of before) if (!now.has(id)) forgetGroup(id)
  data.revision++
}

export async function openSharing(groupId: number, client = api): Promise<void> {
  if (sharing.groupId !== groupId) {
    Object.assign(sharing, { groupId, people: null, problem: '' })
    noSearch()
  }
  try {
    const [people, me] = await Promise.all([listMembers(groupId, client), getUsername(client)])
    if (sharing.groupId !== groupId) return
    sharing.people = people
    sharing.me = me ?? ''
  } catch (e) {
    if (handleApiError(e) || sharing.groupId !== groupId) return
    console.error('Could not load who is in the group.', e)
    sharing.problem = t.manage.peopleUnread
  }
}

/** Runs one change to who is in the open group, then reads everything again. True when it was done. */
async function change(failed: string, work: (groupId: number) => Promise<unknown>, client: typeof api): Promise<boolean> {
  const groupId = sharing.groupId
  if (groupId === null || sharing.busy) return false
  sharing.busy = true
  sharing.problem = ''
  try {
    await work(groupId)
    await reloadShared(client)
    return true
  } catch (e) {
    if (handleApiError(e)) return false
    console.error(failed, e)
    sharing.problem = [failed, reasonOf(e)].filter(Boolean).join(' ')
    return false
  } finally {
    sharing.busy = false
  }
}

export function addMember(username: string, coOwner: boolean, client = api): Promise<boolean> {
  return change(
    t.manage.addPersonFailed,
    async (groupId) => {
      sharing.people = await setMember(groupId, { username: username.trim(), coOwner }, client)
      noSearch() // whoever was added is no longer to be found
    },
    client,
  )
}

export function removePerson(memberId: string, client = api): Promise<boolean> {
  return change(
    t.manage.removePersonFailed,
    async (groupId) => {
      await removeMember(groupId, memberId, client)
      sharing.people = await listMembers(groupId, client)
    },
    client,
  )
}

/** Takes yourself out of the project: the window closes, since the group is gone for you. */
export async function leaveProject(client = api): Promise<boolean> {
  const me = sharing.people?.members.find((m) => m.username === sharing.me)
  if (!me) return false
  const name = everyGroup().find((g) => g.id === sharing.groupId)?.name
  const left = await change(t.manage.leaveFailed, (groupId) => removeMember(groupId, me.id, client), client)
  if (left) closeWith(t.manage.left(name ?? ''))
  return left
}

/** The window goes: what it showed is not yours to edit like that any more. */
function closeWith(message: string): void {
  sharing.groupId = null
  sharing.people = null
  discardGroup()
  statusNotice.undoable = false
  statusNotice.message = message
}

/** Gives the project to a member; you stay on as co-owner. */
export async function handOverTo(memberId: string, client = api): Promise<boolean> {
  const to = sharing.people?.members.find((m) => m.id === memberId)?.username ?? null
  const name = everyGroup().find((g) => g.id === sharing.groupId)?.name
  const done = await change(t.manage.handFailed, (groupId) => handOver(groupId, memberId, client), client)
  if (done) closeWith(t.manage.handedOver(name ?? '', to))
  return done
}
