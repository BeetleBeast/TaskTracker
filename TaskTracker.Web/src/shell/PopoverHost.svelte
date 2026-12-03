<script lang="ts">
  import AddGroupPopover from '../popovers/AddGroupPopover.svelte'
  import AddMilestonePopover from '../popovers/AddMilestonePopover.svelte'
  import AddTaskPopover from '../popovers/AddTaskPopover.svelte'
  import AddToGroupPopover from '../popovers/AddToGroupPopover.svelte'
  import FilterPopover from '../popovers/FilterPopover.svelte'
  import Popover from '../popovers/Popover.svelte'
  import { closePopover, popover, type PopoverKind } from '../state/popover.svelte'

  const titles: Record<PopoverKind, string> = {
    task: 'Add task',
    group: 'Add group',
    milestone: 'Add milestone',
    filter: 'Filter',
    addToGroup: 'Add to group',
  }
</script>

{#if popover.open}
  <!-- Keyed, so switching kind makes a new popover that takes focus again. -->
  {#key popover.open}
    <Popover title={titles[popover.open]} onclose={closePopover}>
      {#snippet children()}
        {#if popover.open === 'task'}
          <AddTaskPopover />
        {:else if popover.open === 'group'}
          <AddGroupPopover />
        {:else if popover.open === 'milestone'}
          <AddMilestonePopover />
        {:else if popover.open === 'filter'}
          <FilterPopover />
        {:else if popover.open === 'addToGroup'}
          <AddToGroupPopover />
        {/if}
      {/snippet}
    </Popover>
  {/key}
{/if}
