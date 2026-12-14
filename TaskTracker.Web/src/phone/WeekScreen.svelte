<script lang="ts">
  import { countTasks, listTasks } from '../api/tasks'
  import type { Task } from '../api/types'
  import { localDate } from '../lib/dashboard'
  import { dayName, dueLine, type Week } from '../lib/week'
  import { data } from '../state/data.svelte'
  import { handleApiError } from '../state/session.svelte'
  import { openTask } from '../state/task-popover.svelte'
  import { outbox, phone, openAdd, snapshots } from './app-state.svelte'
  import StatusLines from './StatusLines.svelte'
  import TaskRow from './TaskRow.svelte'
  import { latestOnly, loadWeek, outboxEntryOf, withOutbox } from './week-load'

  // The start screen: overdue, today, then each day of the week; "No date" folded at the end.

  let now = $state(new Date())
  $effect(() => {
    const timer = setInterval(() => (now = new Date()), 60_000)
    return () => clearInterval(timer)
  })
  const today = $derived(localDate(now))

  let offset = $state(0)
  let loaded = $state.raw<{ week: Week; readAt: Date | null } | null>(null)
  let failed = $state(false)
  let loading = $state(false)
  let undatedOpen = $state(false)
  const offline = $derived(loaded?.readAt != null)

  const nextRead = latestOnly()

  async function load() {
    const current = nextRead()
    loading = true
    try {
      const read = await loadWeek({ list: listTasks, count: countTasks, snapshots, now: new Date(), offset })
      if (!current()) return
      loaded = read
      failed = false
      phone.offline = loaded.readAt !== null
      // The server answered: whatever waits in the outbox can go now.
      if (loaded.readAt === null && phone.entries.length > 0) void outbox.flush()
    } catch (error) {
      if (!current() || handleApiError(error)) return
      failed = true
      phone.offline = true
    } finally {
      if (current()) loading = false
    }
  }

  // Read again for another week, a new day, a change elsewhere (data.revision) or a task that left the outbox.
  $effect(() => {
    void [offset, today, data.revision, phone.revision]
    void load()
  })

  const week = $derived(loaded ? withOutbox(loaded.week, phone.entries, now) : null)

  function open(task: Task, opener: HTMLElement) {
    const entry = outboxEntryOf(task, phone.entries)
    // A refused task opens to be fixed; a waiting one opens the list, where it can only be deleted.
    if (entry?.state === 'needs-look') openAdd(entry)
    else if (entry) phone.outboxOpen = true
    else void openTask(task.id, opener, undefined, task)
  }

  function progress(task: Task) {
    phone.progressTask = task
  }

  const pendingOf = (task: Task) => outboxEntryOf(task, phone.entries)?.state ?? null

  function noteOf(task: Task, shownOn: string | null): string {
    if (task.id < 0) return ''
    const line = dueLine(task, shownOn, now)
    return line.late ?? line.due ?? ''
  }

  // Pull down to read again, and swipe sideways for another week.
  let scroller = $state<HTMLElement>()
  let start: { x: number; y: number; top: number } | null = null
  let pull = $state(0)
  const PULL = 64
  const SWIPE = 80

  function ontouchstart(event: TouchEvent) {
    const t = event.touches[0]
    start = { x: t.clientX, y: t.clientY, top: scroller?.scrollTop ?? 0 }
  }

  function ontouchmove(event: TouchEvent) {
    if (!start) return
    const t = event.touches[0]
    const dy = t.clientY - start.y
    pull = start.top <= 0 && dy > 0 && Math.abs(dy) > Math.abs(t.clientX - start.x) ? Math.min(dy, PULL * 1.5) : 0
  }

  // Passive listeners: the list scrolls as usual; these only watch.
  $effect(() => {
    const el = scroller
    if (!el) return
    const cancel = () => ((pull = 0), (start = null))
    el.addEventListener('touchstart', ontouchstart, { passive: true })
    el.addEventListener('touchmove', ontouchmove, { passive: true })
    el.addEventListener('touchend', ontouchend)
    el.addEventListener('touchcancel', cancel)
    return () => {
      el.removeEventListener('touchstart', ontouchstart)
      el.removeEventListener('touchmove', ontouchmove)
      el.removeEventListener('touchend', ontouchend)
      el.removeEventListener('touchcancel', cancel)
    }
  })

  function ontouchend(event: TouchEvent) {
    if (!start) return
    const t = event.changedTouches[0]
    const [dx, dy] = [t.clientX - start.x, t.clientY - start.y]
    if (pull >= PULL) void load()
    else if (Math.abs(dx) > SWIPE && Math.abs(dx) > Math.abs(dy) * 1.5 && !offline) offset = Math.max(0, offset + (dx < 0 ? 1 : -1))
    pull = 0
    start = null
  }
</script>

<section class="screen" aria-label="Week">
  <header>
    <h1>{offset === 0 ? `Today, ${dayName(today, true)}` : week ? `${dayName(week.days[0].day, true)} to ${dayName(week.days[6].day, true)}` : 'Week'}</h1>
    <div class="sub">
      <span>{offset === 0 ? 'This week' : offset === 1 ? 'Next week' : `In ${offset} weeks`}</span>
      {#if !offline}
        <span class="arrows">
          <button type="button" aria-label="Week before" disabled={offset === 0} onclick={() => (offset = Math.max(0, offset - 1))}>‹</button>
          <button type="button" aria-label="Week after" onclick={() => offset++}>›</button>
        </span>
      {/if}
    </div>
  </header>

  <StatusLines readAt={loaded?.readAt ?? null} />

  <div class="scroll" bind:this={scroller}>
    {#if pull > 0}
      <p class="pull" style:height="{pull}px">{pull >= PULL ? 'Release to refresh' : 'Pull to refresh'}</p>
    {/if}

    {#if failed && !week}
      <div class="empty-state">
        <p>Can’t reach the server, and there is no copy of the week on this phone yet.</p>
        <button type="button" onclick={() => void load()}>Try again</button>
      </div>
    {:else if !week}
      <p class="quiet" aria-busy="true">{loading ? 'Loading…' : ''}</p>
    {:else}
      {#if week.overdue.length > 0}
        <h2 class="overdue">! {week.overdue.length} overdue</h2>
        <ul>
          {#each week.overdue as task (task.id)}
            <TaskRow {task} overdue pending={pendingOf(task)} note={noteOf(task, null)} onopen={(el) => open(task, el)} onprogress={() => progress(task)} />
          {/each}
        </ul>
      {/if}

      {#each week.days as { day, tasks }, index (day)}
        <h2>{offset === 0 && index === 0 ? 'Today' : dayName(day, false)}</h2>
        {#if tasks.length === 0}
          <p class="quiet">Nothing planned</p>
        {:else}
          <ul>
            {#each tasks as task (task.id)}
              <TaskRow {task} pending={pendingOf(task)} note={noteOf(task, day)} onopen={(el) => open(task, el)} onprogress={() => progress(task)} />
            {/each}
          </ul>
        {/if}
      {/each}

      {#if week.undated.length > 0}
        <button type="button" class="fold" aria-expanded={undatedOpen} onclick={() => (undatedOpen = !undatedOpen)}>
          No date <span class="count">{week.undated.length}</span> <span aria-hidden="true">{undatedOpen ? '⌃' : '⌄'}</span>
        </button>
        {#if undatedOpen}
          <ul>
            {#each week.undated as task (task.id)}
              <TaskRow {task} pending={pendingOf(task)} onopen={(el) => open(task, el)} onprogress={() => progress(task)} />
            {/each}
          </ul>
        {/if}
      {/if}
    {/if}
  </div>
</section>
