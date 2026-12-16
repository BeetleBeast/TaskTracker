<script lang="ts">
  import AddGroupPopover from '../popovers/AddGroupPopover.svelte'
  import AddMilestonePopover from '../popovers/AddMilestonePopover.svelte'
  import AddSwitch from '../popovers/AddSwitch.svelte'
  import AddTaskPopover from '../popovers/AddTaskPopover.svelte'
  import AddToGroupPopover from '../popovers/AddToGroupPopover.svelte'
  import AppPopover from '../popovers/AppPopover.svelte'
  import CalendarPopover from '../popovers/CalendarPopover.svelte'
  import EditGroupPopover from '../popovers/EditGroupPopover.svelte'
  import EditMilestonePopover from '../popovers/EditMilestonePopover.svelte'
  import FinishGatePopover from '../popovers/FinishGatePopover.svelte'
  import PasswordPopover from '../popovers/PasswordPopover.svelte'
  import Popover from '../popovers/Popover.svelte'
  import RequestsPopover from '../popovers/RequestsPopover.svelte'
  import ShortcutsPopover from '../popovers/ShortcutsPopover.svelte'
  import TaskPopover from '../popovers/TaskPopover.svelte'
  import TaskView from '../popovers/TaskView.svelte'
  import UsernamePopover from '../popovers/UsernamePopover.svelte'
  import WaitingPopover from '../popovers/WaitingPopover.svelte'
  import { health } from '../state/health.svelte'
  import { closeGroup, closeMilestone } from '../state/manage.svelte'
  import { closePopover, openPopover, popover, type PopoverKind } from '../state/popover.svelte'
  import { closeTask } from '../state/task-popover.svelte'

  const titles: Record<PopoverKind, string> = {
    task: 'Add task',
    group: 'Add group',
    milestone: 'Add milestone',
    addToGroup: 'Add to group',
    view: 'Task',
    edit: 'Edit task',
    editGroup: 'Group',
    editMilestone: 'Milestone',
    waiting: 'Waiting on',
    shortcuts: 'Keyboard and mouse shortcuts',
    calendar: 'Calendar feed',
    app: 'Alerts and app',
    finishGate: 'Can’t finish yet',
    password: 'Change password',
    username: 'Username',
    requests: 'Waiting for approval',
  }

  /** Closing an open task, group or milestone keeps what was typed about it. */
  const closers: Partial<Record<PopoverKind, () => void>> = { view: closeTask, edit: closeTask, editGroup: closeGroup, editMilestone: closeMilestone }
  const medium: readonly PopoverKind[] = ['task', 'group', 'milestone', 'editGroup', 'editMilestone', 'calendar', 'app', 'finishGate', 'requests']
</script>

{#if popover.open}
  <!-- Keyed, so switching kind makes a new popover that takes focus again. -->
  {#key popover.open}
    <Popover
      title={titles[popover.open]}
      onclose={closers[popover.open] ?? closePopover}
      size={popover.open === 'view' || popover.open === 'edit' || popover.open === 'shortcuts' ? 'wide' : medium.includes(popover.open) ? 'medium' : 'narrow'}
    >
      {#snippet children()}
        {#if popover.switching && (popover.open === 'task' || popover.open === 'group' || popover.open === 'milestone')}
          <AddSwitch
            kind={popover.open}
            away={health.cachedAt !== null || health.problem !== null}
            onpick={(kind) => openPopover(kind, popover.opener, true)}
          />
        {/if}
        {#if popover.open === 'task'}
          <AddTaskPopover />
        {:else if popover.open === 'group'}
          <AddGroupPopover />
        {:else if popover.open === 'milestone'}
          <AddMilestonePopover />
        {:else if popover.open === 'addToGroup'}
          <AddToGroupPopover />
        {:else if popover.open === 'view'}
          <TaskView />
        {:else if popover.open === 'edit'}
          <TaskPopover />
        {:else if popover.open === 'editGroup'}
          <EditGroupPopover />
        {:else if popover.open === 'editMilestone'}
          <EditMilestonePopover />
        {:else if popover.open === 'waiting'}
          <WaitingPopover />
        {:else if popover.open === 'shortcuts'}
          <ShortcutsPopover />
        {:else if popover.open === 'calendar'}
          <CalendarPopover />
        {:else if popover.open === 'app'}
          <AppPopover />
        {:else if popover.open === 'finishGate'}
          <FinishGatePopover />
        {:else if popover.open === 'password'}
          <PasswordPopover />
        {:else if popover.open === 'username'}
          <UsernamePopover />
        {:else if popover.open === 'requests'}
          <RequestsPopover />
        {/if}
      {/snippet}
    </Popover>
  {/key}
{/if}
