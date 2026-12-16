import { t } from '../i18n'
import { api } from '../api/client'
import { createGroup, setMember } from '../api/groups'
import { createMilestone } from '../api/milestones'
import { createTask } from '../api/tasks'
import { OPEN_STATUSES, type Group, type Task } from '../api/types'
import { reasonOf } from '../api/unwrap'
import { groupRequest, milestoneRequest, taskRequest, validateGroup, validateMilestone, validateTask } from '../lib/forms'
import { offersPeople, withPerson } from '../lib/new-people'
import { bump, data, loadReference } from './data.svelte'
import { openGroup } from './manage.svelte'
import { clearDraft, closePopover, drafts, popover, submission, unseenFailures } from './popover.svelte'
import { handleApiError, session } from './session.svelte'
import { sharing } from './sharing.svelte'
import { statusNotice } from './status-changes.svelte'
import { openTask } from './task-popover.svelte'

type Kind = 'task' | 'group' | 'milestone'

/** Returns true once the item has been created and its draft and popover cleared away. */
async function submit(kind: Kind, invalid: string[], create: () => Promise<unknown>, keepOpen = false): Promise<boolean> {
  const form = submission[kind]
  if (form.busy) return false
  form.problems = invalid
  if (invalid.length > 0) return false
  form.busy = true
  try {
    await create()
  } catch (e) {
    // On a 401 the draft and the popover stay, to be sent again after signing in.
    if (!handleApiError(e)) {
      const message = [t.form.addFailed[kind], reasonOf(e)].filter(Boolean).join(' ')
      console.error(message, e)
      form.problems = [message]
      if (popover.open !== kind) unseenFailures.add(kind)
    }
    return false
  } finally {
    form.busy = false
  }
  clearDraft(kind)
  // The user may have closed this popover, or opened another, while the request ran.
  if (popover.open === kind && !keepOpen) closePopover()
  return true
}

/** Fetches the groups and milestones again after a change to one, then has the views refetch. */
export async function refresh(client: typeof api): Promise<void> {
  // The change was made, so a failed reload must not be reported as a failure of it.
  await loadReference(client).catch((e) => console.warn('Could not reload groups and milestones.', e))
  bump()
}

/** What happens after adding: close, start the next task, or open the new one. */
export type AddMode = 'close' | 'another' | 'open'

export async function submitTask(client = api, mode: AddMode = 'close'): Promise<void> {
  const draft = drafts.task
  const opener = popover.opener
  let created: Task | null = null
  const create = async () => (created = await createTask(taskRequest(draft), client))
  if (!(await submit('task', validateTask(draft), create, mode === 'another'))) return
  // The next task starts where this one went.
  drafts.task.status = OPEN_STATUSES.includes(draft.status) ? draft.status : 'ToDo'
  drafts.task.groupIds = [...draft.groupIds]
  bump()
  if (mode === 'open' && created) await openTask((created as Task).id, opener, client)
}

/** True once the group is there, also when not everyone could be added to it. */
export async function submitGroup(client = api): Promise<boolean> {
  const draft = drafts.group
  const opener = popover.opener
  const people = offersPeople(session.accountsOn, draft.parentId, data.groups)
    ? withPerson(draft.members, draft.username, draft.coOwner)
    : []
  let created: Group | null = null
  const failed: string[] = []
  const create = async () => {
    const group = (created = await createGroup(groupRequest(draft), client))
    // The group is there now, so nothing from here on may fail the add: pressing again would make another.
    for (const person of people) {
      try {
        await setMember(group.id, person, client)
      } catch (e) {
        handleApiError(e)
        console.error(`Could not add ${person.username} to the group.`, e)
        failed.push([t.changes.addedButNot(person.username), reasonOf(e) || t.changes.couldNotBeDone].join(' '))
      }
    }
  }
  if (!(await submit('group', validateGroup(draft), create))) return false
  await refresh(client)
  if (failed.length > 0 && created) showNotAdded((created as Group).id, failed.join(' '), opener, client)
  return true
}

/** The new group's own window has People, where the rest can be added. */
function showNotAdded(groupId: number, message: string, opener: HTMLElement | null, client: typeof api): void {
  // Another window was opened while this ran: it stays.
  if (popover.open !== null) {
    statusNotice.undoable = false
    statusNotice.message = message
    return
  }
  Object.assign(sharing, { groupId, people: null, problem: message })
  void openGroup(groupId, opener, client)
}

export async function submitMilestone(client = api): Promise<boolean> {
  const draft = drafts.milestone
  const create = () => createMilestone(milestoneRequest(draft), client)
  if (!(await submit('milestone', validateMilestone(draft), create))) return false
  await refresh(client)
  return true
}
