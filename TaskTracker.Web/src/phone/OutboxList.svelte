<script lang="ts">
  import { phone, outbox, openAdd } from './app-state.svelte'
  import BottomSheet from './BottomSheet.svelte'

  // What waits on the phone to be sent: each task, whether it is waiting or was refused, and a way to drop it.
  // Only a refused task can be changed: a waiting one may have reached the server already (see outbox.ts).
  const close = () => (phone.outboxOpen = false)

  function fix(key: string) {
    const entry = phone.entries.find((e) => e.key === key)
    if (entry?.state !== 'needs-look') return
    close()
    openAdd(entry)
  }
</script>

<BottomSheet open={phone.outboxOpen} onclose={close} label="Not sent yet">
  <h2 class="sheet-title">Not sent yet</h2>
  <p class="sheet-hint">These go to the server by themselves once it answers.</p>
  {#if phone.entries.length === 0}
    <p class="quiet">Everything has been sent.</p>
  {:else}
    <ul class="outbox">
      {#each phone.entries as entry (entry.key)}
        <li>
          {#if entry.state === 'needs-look'}
            <button type="button" class="what" onclick={() => fix(entry.key)}>
              <span class="title">{entry.task.title}</span>
              <span class="problem">Needs a look: {entry.problem}</span>
            </button>
          {:else}
            <div class="what">
              <span class="title">{entry.task.title}</span>
              <span class="quiet">Waiting</span>
            </div>
          {/if}
          <button type="button" class="drop" aria-label="Delete {entry.task.title}" onclick={() => void outbox.remove(entry.key)}>✕</button>
        </li>
      {/each}
    </ul>
    <button type="button" class="wide" onclick={() => void outbox.flush()}>Send now</button>
  {/if}
</BottomSheet>
