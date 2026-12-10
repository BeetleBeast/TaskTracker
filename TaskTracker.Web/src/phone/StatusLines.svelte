<script lang="ts">
  import { phone } from './app-state.svelte'

  // Under a screen's title: that what is shown is an older copy, and that tasks are waiting to be sent.
  let { readAt }: { readAt: Date | null } = $props()

  const time = (d: Date) => `${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`
  const sameDay = (d: Date) => d.toDateString() === new Date().toDateString()
  const shown = $derived(readAt ? (sameDay(readAt) ? time(readAt) : `${readAt.toLocaleDateString(undefined, { day: 'numeric', month: 'short' })} ${time(readAt)}`) : '')
  const count = $derived(phone.entries.length)
  const parked = $derived(phone.entries.some((e) => e.state === 'needs-look'))
</script>

{#if readAt || count > 0}
  <div class="status-lines">
    {#if readAt}
      <p class="line" role="status"><span class="dot" aria-hidden="true"></span>Offline · showing {shown}</p>
    {/if}
    {#if count > 0}
      <button type="button" class="line out" class:problem={parked} onclick={() => (phone.outboxOpen = true)}>
        <span class="dot" aria-hidden="true"></span>{count} task{count === 1 ? '' : 's'} not sent yet{parked ? ' · Needs a look' : ''} <span aria-hidden="true">›</span>
      </button>
    {/if}
  </div>
{/if}
