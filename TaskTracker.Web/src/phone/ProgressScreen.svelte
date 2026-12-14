<script lang="ts">
  import { listTasks } from '../api/tasks'
  import { OPEN_STATUSES, type Task } from '../api/types'
  import { data } from '../state/data.svelte'
  import { handleApiError } from '../state/session.svelte'
  import { phone, snapshots } from './app-state.svelte'
  import { progressRows } from './progress'
  import StatusLines from './StatusLines.svelte'
  import TaskRow from './TaskRow.svelte'

  // Every open task with a target, the ones with a due date first. A tap opens the progress sheet.

  let loaded = $state.raw<{ rows: Task[]; readAt: Date | null } | null>(null)
  let failed = $state(false)
  let loading = $state(false)

  async function load() {
    loading = true
    try {
      // The API has no "has a target" filter: read the open tasks and keep the ones with one.
      const { items } = await listTasks({ status: [...OPEN_STATUSES], limit: 500 })
      const rows = progressRows(items)
      loaded = { rows, readAt: null }
      failed = false
      phone.offline = false
      await snapshots.save('progress', rows, new Date())
    } catch (error) {
      if (handleApiError(error)) return
      const kept = await snapshots.load<Task[]>('progress')
      if (kept) loaded = { rows: kept.value, readAt: kept.readAt }
      failed = !kept
      phone.offline = true
    } finally {
      loading = false
    }
  }

  $effect(() => {
    void [data.revision, phone.revision]
    void load()
  })

  const rows = $derived(loaded?.rows ?? [])
</script>

<section class="screen" aria-label="Progress">
  <header>
    <h1>Progress</h1>
    <div class="sub">
      <span>{loaded ? `${rows.length} ${rows.length === 1 ? 'task' : 'tasks'} with a target` : ''}</span>
    </div>
  </header>

  <StatusLines readAt={loaded?.readAt ?? null} />

  <div class="scroll">
    {#if failed && !loaded}
      <div class="empty-state">
        <p>Can’t reach the server, and there is no copy of the progress list on this phone yet.</p>
        <button type="button" onclick={() => void load()}>Try again</button>
      </div>
    {:else if !loaded}
      <p class="quiet" aria-busy="true">{loading ? 'Loading…' : ''}</p>
    {:else if rows.length === 0}
      <p class="quiet">No open task has a target. Give one a target in All to track it here.</p>
    {:else}
      <ul>
        {#each rows as task (task.id)}
          <TaskRow {task} onopen={() => (phone.progressTask = task)} onprogress={() => (phone.progressTask = task)} />
        {/each}
      </ul>
    {/if}
  </div>
</section>
