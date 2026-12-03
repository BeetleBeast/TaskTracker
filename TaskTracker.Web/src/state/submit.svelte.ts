import { api, ChangedElsewhereError } from '../api/client'
import { createGroup } from '../api/groups'
import { createMilestone } from '../api/milestones'
import { createTask } from '../api/tasks'
import { groupRequest, milestoneRequest, taskRequest, validateGroup, validateMilestone, validateTask } from '../lib/forms'
import { bump, loadReference } from './data.svelte'
import { clearDraft, closePopover, drafts, popover, submission, unseenFailures } from './popover.svelte'
import { handleApiError } from './session.svelte'

type Kind = 'task' | 'group' | 'milestone'

/** Returns true once the item has been created and its draft and popover cleared away. */
async function submit(kind: Kind, invalid: string[], create: () => Promise<unknown>): Promise<boolean> {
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
      const why = e instanceof ChangedElsewhereError && e.detail ? ` ${e.detail}` : ''
      const message = `Could not add the ${kind}.${why}`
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
  if (popover.open === kind) closePopover()
  return true
}

/** Fetches the new group or milestone, then has the views refetch. */
async function refresh(client: typeof api): Promise<void> {
  // The item was added, so a failed reload must not be reported as a failed add.
  await loadReference(client).catch((e) => console.warn('Could not reload groups and milestones.', e))
  bump()
}

export async function submitTask(client = api): Promise<void> {
  const draft = drafts.task
  if (await submit('task', validateTask(draft), () => createTask(taskRequest(draft), client))) bump()
}

export async function submitGroup(client = api): Promise<void> {
  const draft = drafts.group
  if (await submit('group', validateGroup(draft), () => createGroup(groupRequest(draft), client))) await refresh(client)
}

export async function submitMilestone(client = api): Promise<void> {
  const draft = drafts.milestone
  const create = () => createMilestone(milestoneRequest(draft), client)
  if (await submit('milestone', validateMilestone(draft), create)) await refresh(client)
}
