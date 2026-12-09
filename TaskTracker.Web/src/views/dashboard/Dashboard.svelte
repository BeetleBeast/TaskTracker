<script lang="ts">
  import FirstSteps from '../../components/FirstSteps.svelte'
  import { listGroups } from '../../api/groups'
  import { countTasks, listTasks, type TaskQuery } from '../../api/tasks'
  import { OPEN_STATUSES, type Task } from '../../api/types'
  import { draggedTasks } from '../../lib/board-drag'
  import { loadUndated, localDate, openMilestones, UNDATED_FEW, weekQueries, withLastDay } from '../../lib/dashboard'
  import { combineQueries, searchDebounce, toTaskQuery } from '../../lib/filter'
  import { arrangeWeek } from '../../lib/week'
  import { data } from '../../state/data.svelte'
  import { filter } from '../../state/filter.svelte'
  import { health } from '../../state/health.svelte'
  import { selected, toggle } from '../../state/selection.svelte'
  import { handleApiError } from '../../state/session.svelte'
  import { planTasks } from '../../state/status-changes.svelte'
  import { touchBoard } from '../board/touch-board'
  import Groups from './Groups.svelte'
  import Milestones from './Milestones.svelte'
  import NoDate from './NoDate.svelte'
  import Week from './Week.svelte'

  const LAST_DAY = 'tasktracker.dashboard.day'

  /** The day last read from the server itself; offline, its queries are the ones kept. */
  function lastDay(day?: string): string | null {
    try {
      if (day) localStorage.setItem(LAST_DAY, day)
      return localStorage.getItem(LAST_DAY)
    } catch {
      return null
    }
  }

  /** The time the page works from. It moves on every minute, so lateness counts up and a new day starts. */
  let now = $state(new Date())
  $effect(() => {
    const timer = setInterval(() => (now = new Date()), 60_000)
    return () => clearInterval(timer)
  })
  const today = $derived(localDate(now))

  /** Weeks ahead of this one. */
  let offset = $state(0)
  const offline = $derived(health.cachedAt !== null)
  /** Offline only the current week was kept. */
  const shownOffset = $derived(offline ? 0 : offset)

  type Loaded = Awaited<ReturnType<typeof fetchDashboard>>

  async function fetchDashboard(narrow: TaskQuery, milestoneIds: number[], day: Date, weekOffset: number) {
    // A query the filter rules out is answered here, without a request.
    const list = async (view: TaskQuery) => {
      const query = combineQueries(view, narrow)
      return query ? await listTasks(query) : { items: [] as Task[], total: 0 }
    }
    const count = async (view: TaskQuery) => {
      const query = combineQueries(view, narrow)
      return query ? countTasks(query) : 0
    }
    const progressOf = async (milestoneId: number) => {
      const [done, open] = await Promise.all([
        count({ milestoneId, status: ['Done'] }),
        count({ milestoneId, status: [...OPEN_STATUSES] }),
      ])
      return [milestoneId, { done, open }] as const
    }

    const [pages, undated, progress, groups] = await Promise.all([
      Promise.all(weekQueries(day, weekOffset).map(list)),
      loadUndated(narrow, countTasks, listTasks),
      Promise.all(milestoneIds.map(progressOf)),
      // Adding a task changes the groups' counts, which data.groups does not reload for.
      listGroups({ archived: false }),
    ])
    const short = pages.filter((page) => page.items.length < page.total)
    return {
      tasks: pages.flatMap((page) => page.items),
      // What a request could not return: `Showing X of Y.`
      shortOf: short.length === 0 ? null : { shown: short.reduce((n, p) => n + p.items.length, 0), of: short.reduce((n, p) => n + p.total, 0) },
      undated: undated.tasks,
      hiddenUndated: undated.hidden,
      progress: new Map(progress),
      taskCounts: new Map(groups.map((g) => [g.id, g.taskCount])),
    }
  }

  const filterKey = $derived(JSON.stringify(toTaskQuery(filter)))
  const milestones = $derived(openMilestones(data.milestones, filter.milestoneId))
  // As text, so that reloading the same milestones does not refetch.
  const milestoneKey = $derived(JSON.stringify(milestones.map((m) => m.id)))

  let result = $state.raw<Loaded | null>(null)
  /** The day the figures shown were read for, when that is not today: offline, the last day read. */
  let readFor = $state.raw<Date | null>(null)
  let failed = $state(false)
  let attempt = $state(0)

  // Only the newest request may show its answer.
  let latest = 0
  const debounce = searchDebounce(filter.search)

  async function load(request: number, narrow: TaskQuery, milestoneIds: number[], weekOffset: number) {
    debounce.loaded(narrow)
    failed = false
    try {
      const real = new Date()
      // A day other than today is the offline fallback, which has only that day's current week.
      const loaded = await withLastDay(real, lastDay(), (day) =>
        fetchDashboard(narrow, milestoneIds, day, localDate(day) === localDate(real) ? weekOffset : 0),
      )
      if (request !== latest) return
      const [year, month, date] = loaded.day.split('-').map(Number)
      readFor = loaded.day === localDate(real) ? null : new Date(year, month - 1, date, 12)
      result = loaded.value
      if (health.cachedAt === null) lastDay(loaded.day)
    } catch (e) {
      if (request !== latest || handleApiError(e)) return
      console.error('Could not load the dashboard.', e)
      result = null
      failed = true
    }
  }

  $effect(() => {
    // Read so that a change, a Retry, another week or a new day runs this again.
    void data.revision
    void attempt
    void today
    const weekOffset = shownOffset
    const narrow: TaskQuery = JSON.parse(filterKey)
    const milestoneIds: number[] = JSON.parse(milestoneKey)
    const request = ++latest
    const timer = setTimeout(() => load(request, narrow, milestoneIds, weekOffset), debounce.delay(narrow))
    return () => {
      clearTimeout(timer)
      latest++
    }
  })

  /** What the week is laid out for: the last day read, when it is not today. */
  const at = $derived(readFor ?? now)
  const week = $derived(result ? arrangeWeek(result.tasks, at, readFor ? 0 : shownOffset) : null)
  // Those with neither date, highest priority first.
  const undated = $derived(result ? arrangeWeek(result.undated, at, 0).undated : [])
  let allUndated = $state(false)

  /** The tasks with a card on the page: a menu on a selected one acts on these only. */
  const listed = (): Task[] =>
    week ? [...week.overdue, ...week.days.flatMap((d) => d.tasks), ...(allUndated ? undated : undated.slice(0, UNDATED_FEW))] : []

  // Dragging a card plans it for another day. A finger drags as the mouse does, and holding selects.
  let dragging = $state.raw<Task[] | null>(null)
  const fingers = touchBoard(
    (id) => draggedTasks(id, selected, listed()).length || 1,
    (id) => toggle(id),
    { scrollPage: true },
  )
  const drag = {
    start(event: DragEvent, id: number) {
      // Without data some browsers do not start the drag at all.
      event.dataTransfer?.setData('text/plain', String(id))
      dragging = draggedTasks(id, selected, listed())
    },
    end: () => (dragging = null),
  }

  /** A drop on a day, or on No date (null). */
  function ondroptasks(day: string | null) {
    const tasks = dragging
    dragging = null
    if (tasks) void planTasks(tasks, day, 'drop')
  }
</script>

<FirstSteps />

{#if failed}
  <p class="error" role="alert">Could not load the dashboard.</p>
  <button type="button" onclick={() => attempt++}>Retry</button>
{:else if !result || !week}
  <p class="empty">Loading…</p>
{:else}
  <!-- Offline the page is only read. -->
  {@const moves = offline ? undefined : drag}
  <div class="page" {@attach offline ? undefined : fingers}>
    <Week
      {week}
      now={at}
      offset={shownOffset}
      {offline}
      onoffset={(next) => (offset = Math.max(0, next))}
      {listed}
      {dragging}
      drag={moves}
      {ondroptasks}
    >
      {#snippet between()}
        <NoDate
          tasks={undated}
          hidden={result.hiddenUndated}
          now={at}
          {listed}
          bind:all={allUndated}
          dragging={offline ? null : dragging}
          drag={moves}
          ondroptasks={() => ondroptasks(null)}
        />
      {/snippet}
    </Week>
    {#if result.shortOf}
      <p class="empty">Showing {result.shortOf.shown} of {result.shortOf.of}.</p>
    {/if}

    <div class="cards">
      <Milestones now={at} progress={result.progress} />
      <Groups taskCounts={result.taskCounts} />
    </div>
  </div>
{/if}

<style>
  .cards {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(min(16rem, 100%), 1fr));
    align-items: start;
    gap: 1rem;
    margin: 1rem 0;
  }

  .empty {
    margin: 0;
    color: var(--muted);
  }
</style>
