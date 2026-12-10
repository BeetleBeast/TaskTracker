import { api, ifMatch } from './client'
import type { components } from './schema'
import type { NewTask, Status, Task, TaskPatch } from './types'
import { unwrap } from './unwrap'

export type TaskQuery = {
  status?: Status[]
  groupId?: number[]
  parentId?: number
  topLevel?: boolean
  overdue?: boolean
  milestoneId?: number
  search?: string
  dueFrom?: string
  dueTo?: string
  scheduledFrom?: string
  scheduledTo?: string
  followUpFrom?: string
  followUpTo?: string
  remindFrom?: string
  remindTo?: string
  minPriority?: number
  sort?: 'DueDate' | 'CreatedAt' | 'Priority' | 'Title' | 'Rank'
  order?: 'Asc' | 'Desc'
  limit?: number
  offset?: number
}

export async function listTasks(query: TaskQuery, client = api): Promise<{ items: Task[]; total: number }> {
  return unwrap(await client.GET('/api/Tasks', { params: { query } }))
}

export async function countTasks(query: TaskQuery, client = api): Promise<number> {
  const page = await listTasks({ ...query, limit: 1 }, client)
  return page.total
}

export async function createTask(body: NewTask, client = api): Promise<Task> {
  return unwrap(await client.POST('/api/Tasks', { body }))
}

/**
 * Creates a task once per `key` (the Idempotency-Key header): sent again with the same key, the server returns the
 * task the first send made instead of a second one. The phone app's outbox sends every new task this way.
 */
export async function createTaskOnce(body: NewTask, key: string, client = api): Promise<Task> {
  return unwrap(await client.POST('/api/Tasks', { body, params: { header: { 'Idempotency-Key': key } } }))
}

export async function setTaskGroups(
  task: Pick<Task, 'id' | 'version'>,
  groupIds: number[],
  client = api,
): Promise<Task> {
  return unwrap(
    await client.PUT('/api/Tasks/{id}/groups', {
      params: { path: { id: task.id }, header: ifMatch(task.version) },
      body: { groupIds },
    }),
  )
}

/** The path and If-Match header of a write to one task. */
const writing = (task: Pick<Task, 'id' | 'version'>) => ({
  params: { path: { id: task.id }, header: ifMatch(task.version) },
})

export async function getTask(id: number, client = api): Promise<Task> {
  return unwrap(await client.GET('/api/Tasks/{id}', { params: { path: { id } } }))
}

/** Changes only the fields in `patch`; a null clears one. */
export async function patchTask(task: Pick<Task, 'id' | 'version'>, patch: TaskPatch, client = api): Promise<Task> {
  return unwrap(await client.PATCH('/api/Tasks/{id}', { ...writing(task), body: patch }))
}

/**
 * Completes the task. For a milestone's finish task, `moveOpenTasksTo` first moves the milestone's other open tasks
 * to that milestone; without it, open ones make the server refuse (409, “Milestone has open tasks”).
 */
export async function completeTask(task: Pick<Task, 'id' | 'version'>, client = api, moveOpenTasksTo?: number): Promise<Task> {
  const body = moveOpenTasksTo === undefined ? undefined : { moveOpenTasksTo }
  return unwrap(await client.POST('/api/Tasks/{id}/complete', { ...writing(task), body }))
}

/** Moves a repeating task to its next occurrence without counting this one as done. */
export async function skipTask(task: Pick<Task, 'id' | 'version'>, client = api): Promise<Task> {
  return unwrap(await client.POST('/api/Tasks/{id}/skip', writing(task)))
}

export async function reopenTask(task: Pick<Task, 'id' | 'version'>, client = api): Promise<Task> {
  return unwrap(await client.POST('/api/Tasks/{id}/reopen', writing(task)))
}

export async function setTaskMilestone(
  task: Pick<Task, 'id' | 'version'>,
  milestoneId: number | null,
  client = api,
): Promise<Task> {
  return unwrap(await client.PUT('/api/Tasks/{id}/milestone', { ...writing(task), body: { milestoneId } }))
}

export type Note = components['schemas']['NoteResponse']
export type NoteKind = NonNullable<components['schemas']['NullableOfNoteKind']>
export type Completion = components['schemas']['CompletionResponse']
export type Link = components['schemas']['LinkDto']

export async function listNotes(taskId: number, client = api): Promise<{ items: Note[]; total: number }> {
  return unwrap(await client.GET('/api/tasks/{taskId}/notes', { params: { path: { taskId }, query: { limit: 500 } } }))
}

export async function addNote(taskId: number, body: string, kind: NoteKind | null, client = api): Promise<Note> {
  return unwrap(await client.POST('/api/tasks/{taskId}/notes', { params: { path: { taskId } }, body: { body, kind } }))
}

export async function listCompletions(id: number, client = api): Promise<{ items: Completion[]; total: number }> {
  return unwrap(await client.GET('/api/Tasks/{id}/completions', { params: { path: { id }, query: { limit: 50 } } }))
}

export async function setTaskLinks(task: Pick<Task, 'id' | 'version'>, links: Link[], client = api): Promise<Task> {
  return unwrap(await client.PUT('/api/Tasks/{id}/links', { ...writing(task), body: { links } }))
}

export async function setTaskAssignee(task: Pick<Task, 'id' | 'version'>, assignee: string | null, client = api): Promise<Task> {
  return unwrap(await client.PUT('/api/Tasks/{id}/assignee', { ...writing(task), body: { assignee } }))
}

export async function setTaskBlockedBy(task: Pick<Task, 'id' | 'version'>, blockedBy: number[], client = api): Promise<Task> {
  return unwrap(await client.PUT('/api/Tasks/{id}/blocked-by', { ...writing(task), body: { blockedBy } }))
}

export type CopyOptions = components['schemas']['CopyTaskRequest']

/** A copy of the task and, unless `options` says otherwise, its subtasks, as new tasks. Returns the copy of the task itself. */
export async function copyTask(id: number, options: CopyOptions = {}, client = api): Promise<Task> {
  const result = unwrap(await client.POST('/api/Tasks/{id}/copy', { params: { path: { id } }, body: options }))
  return result.root as Task
}

/** Puts the task before or after a sibling in the manual order. Without a version: only its place changes. */
export async function placeTask(id: number, place: { before: number } | { after: number }, client = api): Promise<Task> {
  return unwrap(await client.POST('/api/Tasks/{id}/move', { params: { path: { id } }, body: place }))
}

export async function deleteTask(task: Pick<Task, 'id' | 'version'>, client = api): Promise<void> {
  const result = await client.DELETE('/api/Tasks/{id}', writing(task))
  // Nothing comes back from a delete that worked.
  if (!result.response.ok) unwrap(result)
}
