import { api, ifMatch } from './client'
import type { NewTask, Status, Task } from './types'
import { unwrap } from './unwrap'

export type TaskQuery = {
  status?: Status[]
  groupId?: number[]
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
