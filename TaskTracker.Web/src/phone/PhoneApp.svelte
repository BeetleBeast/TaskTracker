<script lang="ts">
  import { onMount } from 'svelte'
  import { currentAccount, loadAuth } from '../account/auth'
  import Login from '../account/Login.svelte'
  import App from '../App.svelte'
  import Toast from '../components/Toast.svelte'
  import { t } from '../i18n'
  import ConnectionProblem from '../shell/ConnectionProblem.svelte'
  import PopoverHost from '../shell/PopoverHost.svelte'
  import { bump, data, loadReference } from '../state/data.svelte'
  import { live } from '../state/live'
  import { closePopover, openPopover, popover } from '../state/popover.svelte'
  import { startRefresh, uiBusy } from '../state/refresh.svelte'
  import { selected } from '../state/selection.svelte'
  import { checkSignedIn, rememberUser, session, signedIn } from '../state/session.svelte'
  import { preferences } from './storage'
  import type { Group } from '../api/types'
  import { closeAdd, closeProgress, openAdd, outbox, phone, snapshots } from './app-state.svelte'
  import AddSheet from './AddSheet.svelte'
  import OutboxList from './OutboxList.svelte'
  import ProgressScreen from './ProgressScreen.svelte'
  import ProgressSheet from './ProgressSheet.svelte'
  import { sheetHistory } from './sheet-history'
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
      if (session.needsLogin) return // nothing was read: keep the copy as it is
      await snapshots.save('groups', $state.snapshot(data.groups), new Date())
    } catch {
      const kept = await snapshots.load<Group[]>('groups')
      if (kept && data.groups.length === 0) data.groups = kept.value
    }
  }

  /** The kept sign-in is read; no request goes out before. */
  let ready = $state(false)

  /** Everything that reads from the server, once the sign-in is known. */
  async function start() {
    await loadAuth(preferences)
    rememberUser(currentAccount())
    // Before anything can sign in: claiming an outbox that was not read yet would write an empty one.
    await outbox.load()
    const account = currentAccount()
    if (account) await outbox.claim(account)
    ready = true
    void checkSignedIn()
    void loadGroups()
    await outbox.flush()
  }

  function onsignedin(email: string) {
    signedIn(email)
    void loadGroups()
    bump()
  }

  // Android's Back closes the window the + opened on All, as it closes the add sheet.
  $effect(() => {
    if (!popover.open || !popover.switching) return
    return sheetHistory().enter(() => closePopover())
  })

  onMount(() => {
    void start()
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
    // What others changed in a shared project. The All tab is the web app, which does this itself.
    const stopRefresh = startRefresh({
      changes: live.subscribe,
      reload: () => loadGroups().then(bump),
      busy: () => !ready || phone.tab === 'all' || phone.adding || !!phone.progressTask || phone.outboxOpen || session.needsLogin || uiBusy(),
    })
    return () => {
      stopRefresh()
      document.removeEventListener('visibilitychange', onvisible)
      clearInterval(timer)
    }
  })
</script>

<div class="phone-app" class:full={phone.tab === 'all'}>
  <UpdateBanner />
  {#if !ready}
    <!-- A moment, while the kept sign-in is read. -->
  {:else if phone.tab === 'all'}
    <!-- The whole web app, with its own windows and messages. -->
    <App />
    {#if !session.needsLogin && !popover.open && selected.size === 0}
      <button type="button" class="fab" aria-label={t.phone.addAny} onclick={() => openPopover('task', null, true)}>+</button>
    {/if}
  {:else if session.needsLogin}
    <section class="screen sign-in" aria-label={t.phone.signIn}>
      <ConnectionProblem retry={false} />
      <Login {onsignedin} />
    </section>
  {:else}
    {#if phone.tab === 'week'}
      <WeekScreen />
    {:else if phone.tab === 'progress'}
      <ProgressScreen />
    {/if}
    {#if !phone.adding && !phone.progressTask && !phone.outboxOpen && !popover.open}
      <button type="button" class="fab" aria-label={t.phone.addAny} onclick={() => openAdd()}>+</button>
    {/if}
    {#if phone.adding}
      {#key phone.editing?.key}
        <AddSheet open editing={phone.editing ?? undefined} onclose={closeAdd} />
      {/key}
    {/if}
    {#if phone.progressTask}
      {#key phone.progressTask.id}
        <ProgressSheet task={phone.progressTask} online={!phone.offline} onsaved={() => {}} onclose={closeProgress} />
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
