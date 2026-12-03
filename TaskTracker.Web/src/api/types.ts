import type { components } from './schema'

export type Task = components['schemas']['TaskResponse']
export type Group = components['schemas']['GroupResponse']
export type Milestone = components['schemas']['MilestoneResponse']
export type Status = components['schemas']['StatusType']
export type NewTask = components['schemas']['CreateTaskRequest']
export type NewGroup = components['schemas']['GroupRequest']
export type NewMilestone = components['schemas']['MilestoneRequest']
export type TaskPatch = components['schemas']['TaskPatchRequest']

/** The statuses a task can be in while it still needs doing. */
export const OPEN_STATUSES: readonly Status[] = ['Backlog', 'ToDo', 'InProgress', 'Waiting', 'InReview']
