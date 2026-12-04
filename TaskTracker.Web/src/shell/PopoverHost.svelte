<script lang="ts">
  import AddGroupPopover from '../popovers/AddGroupPopover.svelte'
  import AddMilestonePopover from '../popovers/AddMilestonePopover.svelte'
  import AddTaskPopover from '../popovers/AddTaskPopover.svelte'
  import AddToGroupPopover from '../popovers/AddToGroupPopover.svelte'
  import Popover from '../popovers/Popover.svelte'
  import ShortcutsPopover from '../popovers/ShortcutsPopover.svelte'
  import TaskPopover from '../popovers/TaskPopover.svelte'
  import WaitingPopover from '../popovers/WaitingPopover.svelte'
  import { closePopover, popover, type PopoverKind } from '../state/popover.svelte'
  import { closeTask } from '../state/task-popover.svelte'

  const titles: Record<PopoverKind, string> = {
    task: 'Add task',
    group: 'Add group',
    milestone: 'Add milestone',
    addToGroup: 'Add to group',
    edit: 'Task',
    waiting: 'Waiting on',
    shortcuts: 'Keyboard and mouse shortcuts',
  }
</script>

{#if popover.open}
  <!-- Keyed, so switching kind makes a new popover that takes focus again. -->
  {#key popover.open}
    <!-- Closing an open task keeps what was typed about it. -->
    <Popover
      title={titles[popover.open]}
      onclose={popover.open === 'edit' ? closeTask : closePopover}
      size={popover.open === 'edit' || popover.open === 'shortcuts' ? 'wide' : ['task', 'group', 'milestone'].includes(popover.open) ? 'medium' : 'narrow'}
    >
      {#snippet children()}
        {#if popover.open === 'task'}
          <AddTaskPopover />
        {:else if popover.open === 'group'}
          <AddGroupPopover />
        {:else if popover.open === 'milestone'}
          <AddMilestonePopover />
        {:else if popover.open === 'addToGroup'}
          <AddToGroupPopover />
        {:else if popover.open === 'edit'}
          <TaskPopover />
        {:else if popover.open === 'waiting'}
          <WaitingPopover />
        {:else if popover.open === 'shortcuts'}
          <ShortcutsPopover />
        {/if}
      {/snippet}
    </Popover>
  {/key}
{/if}
