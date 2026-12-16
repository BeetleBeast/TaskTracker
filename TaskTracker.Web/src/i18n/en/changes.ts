const was = (count: number) => (count === 1 ? 'was' : 'were')
const those = (title: string | null, count: number) => (title === null ? `${count} tasks` : `“${title}”`)
const next = (date: string | null) => (date === null ? 'moved to its next time' : `next due ${date}`)
const named = (doing: string) => (name?: string) => (name === undefined ? `Could not ${doing}.` : `Could not ${doing} “${name}”.`)

/** What happened after a change: the notices and the problems shown in windows. */
export const changes = {
  addedButNot: (name: string) => `The group was added, but not ${name}:`,
  couldNotBeDone: 'it could not be done.',
  saving: (count: number) => `Saving ${count}…`,
  deleting: (count: number) => `Deleting ${count}…`,
  undoing: (count: number) => `Undoing ${count}…`,
  undone: 'Undone.',
  notPutBack: (count: number, reason: string) => `${count} could not be put back: ${reason}`,

  repeats: (title: string, date: string | null) => `“${title}” repeats: ${next(date)}.`,
  completed: (title: string) => `Completed “${title}”.`,
  completedMany: (count: number) => `Completed ${count} tasks.`,
  movedTo: (title: string, status: string) => `Moved “${title}” to ${status}.`,
  movedMany: (count: number, status: string) => `Moved ${count} tasks to ${status}.`,
  someRepeat: (count: number) => `${count} of them repeat and moved to their next date.`,
  milestoneReached: (name: string) => `Milestone “${name}” is reached.`,
  milestonesReached: (count: number) => `${count} milestones are reached.`,
  keptOpen: (title: string) => `“${title}” was kept open: its milestone still has open tasks.`,
  keptOpenMany: (count: number) => `${count} finish tasks were kept open: their milestones still have open tasks.`,
  cannotMove: (count: number) => `${count} cannot move there.`,
  notChanged: (count: number, reason: string) => `${count} ${was(count)} not changed: ${reason}`,
  notSavedReason: 'it could not be saved.',
  askedWhileSaving: 'Another change was asked for while this one saved: do it again.',

  skippedLast: (title: string) => `Skipped “${title}”. That was its last time, so it is now Done.`,
  skipped: (title: string, date: string | null) => `Skipped “${title}”: ${next(date)}.`,
  couldNotSkip: (title: string) => `Could not skip “${title}”.`,
  deleted: (name: string) => `Deleted “${name}”.`,
  deletedMany: (count: number) => `Deleted ${count} tasks.`,
  keptNotDeleted: (count: number, reasons: string) => `${count} ${was(count)} kept: ${reasons}`,

  // `title` is the one task's, or null when there are `count` of them.
  clearedPriority: (title: string | null, count: number) => `Cleared the priority of ${those(title, count)}.`,
  setPriority: (title: string | null, count: number, priority: string) => `Set ${those(title, count)} to ${priority}.`,
  removedDue: (title: string | null, count: number) => `Removed the due date of ${those(title, count)}.`,
  nowDue: (title: string | null, count: number, date: string) => `${those(title, count)} ${title === null ? 'are' : 'is'} now due ${date}.`,
  removedPlanned: (title: string | null, count: number) => `Removed the planned day of ${those(title, count)}.`,
  plannedFor: (title: string | null, count: number, day: string) => `Planned ${those(title, count)} for ${day}.`,
  keepsDate: (count: number, allDue: boolean) => {
    const what = allDue ? 'a due date' : 'a due or follow-up date'
    return `${count} ${count === 1 ? 'has' : 'have'} ${what} and ${count === 1 ? 'stays' : 'stay'} on it.`
  },
  finishedLeft: (count: number) => `${count} finished ${count === 1 ? 'task was left as it is' : 'tasks were left as they are'}.`,
  reordered: (title: string) => `Reordered “${title}”.`,
  couldNotReorder: (title: string) => `Could not reorder “${title}”.`,
  reopenedNotMoved: (status: string) => `It was reopened as To do, but not moved back to ${status}.`,

  aGroup: 'a group',
  addedLabel: (names: string, count: number) => `Added ${names} to ${count} ${count === 1 ? 'task' : 'tasks'}`,
  removedLabel: (name: string, title: string) => `Removed ${name} from ${title}`,
  removedManyLabel: (name: string, count: number) => `Removed ${name} from ${count} ${count === 1 ? 'task' : 'tasks'}`,

  saved: (name: string) => `Saved “${name}”.`,
  unarchived: (name: string) => `Unarchived “${name}”.`,
  archived: (name: string) => `Archived “${name}”. It is under “Archived” in By group.`,
  reached: (name: string) => `Reached “${name}”.`,
  movedOpen: (count: number, target: string) => `${count} open ${count === 1 ? 'task' : 'tasks'} moved to “${target}”.`,
  openAgain: (name: string) => `“${name}” is open again.`,
  checkOpenTasks: 'Check where its open tasks go, then try again.',

  // What could not be done. With a name it goes in the notice, without one in the window that is open.
  failed: {
    saveGroup: named('save the group'),
    archiveGroup: named('archive the group'),
    unarchiveGroup: named('unarchive the group'),
    deleteGroup: named('delete the group'),
    saveMilestone: named('save the milestone'),
    reachMilestone: named('mark it Reached'),
    deleteMilestone: named('delete the milestone'),
    takeBack: named('take it back'),
    addTask: named('add the task'),
    takeTaskOff: named('take the task off'),
  },
  couldNotOpen: (what: 'group' | 'milestone') => `Could not open the ${what}.`,
  noLongerExists: (what: 'group' | 'milestone') => `This ${what} no longer exists.`,
  openAgainAfterChange: (what: 'group' | 'milestone') => `This ${what} changed elsewhere. Close it and open it again.`,
  couldNotSetProgress: (name: string) => `Could not set the progress of “${name}”.`,

  changedElsewhere: 'It was changed elsewhere.',
  requestFailed: (status: number) => `Request failed (${status})`,
}
