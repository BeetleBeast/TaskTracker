<script lang="ts">
  import { onMount } from 'svelte'
  import App from '../App.svelte'
  import Toast from '../components/Toast.svelte'
  import PopoverHost from '../shell/PopoverHost.svelte'
  import { data, loadReference } from '../state/data.svelte'
  import type { Group } from '../api/types'
  import { openAdd, outbox, phone, snapshots } from './app-state.svelte'
  import AddSheet from './AddSheet.svelte'
  import OutboxList from './OutboxList.svelte'
  import ProgressScreen from './ProgressScreen.svelte'
  import ProgressSheet from './ProgressSheet.svelte'
  import TabBar from './TabBar.svelte'
  import UpdateBanner from './UpdateBanner.svelte'
  import { startNative } from './native'
  import WeekScreen from './WeekScreen.svelte'
  import './phone.css'

  // The phone app's shell: Week (the start), Progress and All (the full web app), with the tab bar at the bottom.

  /** The groups for the marks and the Add sheet: from the server, else the copy kept from the last time. */
  async function loadGroups() {
    try {
      await loadReference()
      await snapshots.save('groups', $state.snapshot(data.groups), new Date())
    } catch {
      const kept = await snapshots.load<Group[]>('groups')
      if (kept && data.groups.length === 0) data.groups = kept.value
    }
  }

  onMount(() => {
    void outbox.load().then(() => outbox.flush())
    void loadGroups()
    void startNative()

    // Back in front, and every minute while something waits: try to send it.
    const onvisible = () => {
      if (document.visibilityState === 'visible') {
        void outbox.flush()
        void loadGroups()
      }
    }
    document.addEventListener('visibilitychange', onvisible)
    const timer = setInterval(() => {
      if (phone.entries.some((e) => e.state === 'waiting')) void outbox.flush()
    }, 60_000)
    return () => {
      document.removeEventListener('visibilitychange', onvisible)
      clearInterval(timer)
    }
  })
</script>

<div class="phone-app" class:full={phone.tab === 'all'}>
  <UpdateBanner />
  {#if phone.tab === 'all'}
    <!-- The whole web app, with its own windows and messages. -->
    <App />
  {:else}
    {#if phone.tab === 'week'}
      <WeekScreen />
    {:else if phone.tab === 'progress'}
      <ProgressScreen />
    {/if}
    {#if !phone.adding && !phone.progressTask && !phone.outboxOpen}
      <button type="button" class="fab" aria-label="Add a task" onclick={() => openAdd()}>+</button>
    {/if}
    {#if phone.adding}
      {#key phone.editing?.key}
        <AddSheet open editing={phone.editing ?? undefined} onclose={() => ((phone.adding = false), (phone.editing = null))} />
      {/key}
    {/if}
    {#if phone.progressTask}
      {#key phone.progressTask.id}
        <ProgressSheet task={phone.progressTask} online={!phone.offline} onsaved={() => {}} onclose={() => (phone.progressTask = null)} />
      {/key}
    {/if}
    <PopoverHost />
    <OutboxList />
    <div class="phone-notice">
      <Toast message={phone.notice} onundo={phone.undo ?? undefined} />
    </div>
  {/if}
  <TabBar />
</div>
