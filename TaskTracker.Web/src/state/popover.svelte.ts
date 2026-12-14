import { emptyGroupDraft, emptyMilestoneDraft, emptyTaskDraft } from '../lib/forms'

export type PopoverKind = 'task' | 'group' | 'milestone' | 'addToGroup' | 'view' | 'edit' | 'editGroup' | 'editMilestone' | 'waiting' | 'shortcuts' | 'calendar' | 'app' | 'finishGate' | 'password' | 'username' | 'requests'

export const popover = $state<{ open: PopoverKind | null; opener: HTMLElement | null }>({ open: null, opener: null })

const idle = () => ({ busy: false, problems: [] as string[] })

// Kept outside the components: closing and reopening a popover while its request is in flight
// must not allow a second submit.
export const submission = $state({ task: idle(), group: idle(), milestone: idle() })

/** Forms whose latest attempt failed after they were closed, so nobody has seen the message. */
export const unseenFailures = new Set<PopoverKind>()

export function openPopover(kind: PopoverKind, opener: HTMLElement | null): void {
  // Messages about the last attempt do not belong to a newly opened form.
  const unseen = unseenFailures.delete(kind)
  if (!unseen && (kind === 'task' || kind === 'group' || kind === 'milestone')) submission[kind].problems = []
  popover.open = kind
  popover.opener = opener
}

/** Closes the popover and returns focus to whatever opened it. */
export function closePopover(): void {
  const opener = popover.opener
  popover.open = null
  popover.opener = null
  opener?.focus()
}

// Drafts survive closing a popover, so half-typed work is not lost.
export const drafts = $state({ task: emptyTaskDraft(), group: emptyGroupDraft(), milestone: emptyMilestoneDraft() })

export function clearDraft(kind: 'task' | 'group' | 'milestone'): void {
  if (kind === 'task') drafts.task = emptyTaskDraft()
  else if (kind === 'group') drafts.group = emptyGroupDraft()
  else drafts.milestone = emptyMilestoneDraft()
}
