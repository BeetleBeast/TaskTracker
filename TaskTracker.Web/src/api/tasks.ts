import { api, ifMatch } from './client'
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
  followUpTo?: string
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

export async function completeTask(task: Pick<Task, 'id' | 'version'>, client = api): Promise<Task> {
  return unwrap(await client.POST('/api/Tasks/{id}/complete', writing(task)))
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
