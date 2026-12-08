<script lang="ts">
  import FirstSteps from '../../components/FirstSteps.svelte'
  import { listGroups } from '../../api/groups'
  import { countTasks, listTasks, type TaskQuery } from '../../api/tasks'
  import { OPEN_STATUSES, type Milestone, type Task } from '../../api/types'
  import GroupMark from '../../components/GroupMark.svelte'
  import TaskCard from '../../components/TaskCard.svelte'
  import { dayLabel } from '../../lib/day-picks'
  import {
    dashboardQueries,
    milestonePercent,
    openMilestones,
    tileFilter,
    tileQuery,
    withLastDay,
    type TileKey,
  } from '../../lib/dashboard'
  import { combineQueries, isFilterActive, searchDebounce, toTaskQuery } from '../../lib/filter'
  import { groupOptions, groupsOf, milestoneOptions } from '../../lib/groups'
  import { data } from '../../state/data.svelte'
  import { filter } from '../../state/filter.svelte'
  import { openGroup, openMilestone } from '../../state/manage.svelte'
  import { selected, selectOnClick } from '../../state/selection.svelte'
  import { health } from '../../state/health.svelte'
  import { openTaskMenu } from '../../state/task-menu.svelte'
  import { editTask, openTask } from '../../state/task-popover.svelte'
  import { handleApiError } from '../../state/session.svelte'
  import { goTo } from '../../state/view.svelte'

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

  /** The day whose queries the figures shown came from. */
  let readFor = new Date()

  async function fetchDashboard(narrow: TaskQuery, milestoneIds: number[], today: Date) {
    const queries = dashboardQueries(today)
    // A query the filter rules out is answered here, without a request.
    const count = async (view: TaskQuery) => {
      const query = combineQueries(view, narrow)
      return query ? countTasks(query) : 0
    }
    const list = async (view: TaskQuery) => {
      const query = combineQueries(view, narrow)
      return query ? (await listTasks(query)).items : []
    }
    const progressOf = async (milestoneId: number) => {
      const [done, open] = await Promise.all([
        count({ milestoneId, status: ['Done'] }),
        count({ milestoneId, status: [...OPEN_STATUSES] }),
      ])
      return [milestoneId, { done, open }] as const
    }

    const [overdue, dueThisWeek, waiting, inProgress, overdueList, chaseUp, progress, groups] = await Promise.all([
      count(queries.overdue),
      count(queries.dueThisWeek),
      count(queries.waiting),
      count(queries.inProgress),
      list(queries.overdueList),
      list(queries.chaseUp),
      Promise.all(milestoneIds.map(progressOf)),
      // Adding a task changes the groups' counts, which data.groups does not reload for.
      listGroups({ archived: false }),
    ])
    return {
      counts: { overdue, dueThisWeek, waiting, inProgress },
      overdueList,
      chaseUp,
      progress: new Map(progress),
      taskCounts: new Map(groups.map((g) => [g.id, g.taskCount])),
    }
  }

  const filterKey = $derived(JSON.stringify(toTaskQuery(filter)))
  const milestones = $derived(openMilestones(data.milestones, filter.milestoneId))
  // As text, so that reloading the same milestones does not refetch.
  const milestoneKey = $derived(JSON.stringify(milestones.map((m) => m.id)))
  const allGroups = $derived([...data.groups, ...data.archivedGroups])
  const groupsById = $derived(new Map(allGroups.map((g) => [g.id, g])))
  const byId = $derived(new Map(data.milestones.map((m) => [m.id, m])))
  const reached = $derived(
    data.milestones.filter((m) => m.status === 'Reached' && (filter.milestoneId === null || m.id === filter.milestoneId)),
  )

  /** "Active · 9 Dec" under a milestone's name. */
  function milestoneNote(m: Milestone): string {
    if (m.status === 'Reached') return m.reachedAt ? `Reached ${dayLabel(m.reachedAt.slice(0, 10))}` : 'Reached'
    return m.targetDate ? `${m.status} · ${dayLabel(m.targetDate.slice(0, 10))}` : m.status
  }

  let result = $state.raw<Awaited<ReturnType<typeof fetchDashboard>> | null>(null)
  let failed = $state(false)
  let attempt = $state(0)

  // Only the newest request may show its answer.
  let latest = 0
  const debounce = searchDebounce(filter.search)

  async function load(request: number, narrow: TaskQuery, milestoneIds: number[]) {
    debounce.loaded(narrow)
    failed = false
    try {
      const loaded = await withLastDay(new Date(), lastDay(), (day) => fetchDashboard(narrow, milestoneIds, day))
      if (request !== latest) return
      const [year, month, date] = loaded.day.split('-').map(Number)
      readFor = new Date(year, month - 1, date)
      result = loaded.value
      if (health.cachedAt === null) lastDay(loaded.day)
    } catch (e) {
      if (request !== latest || handleApiError(e)) return
      console.error('Could not load the dashboard.', e)
      result = null
      failed = true
    }
  }

  const TILE_LABELS: Record<TileKey, string> = {
    overdue: 'Overdue',
    dueThisWeek: 'Due this week',
    waiting: 'Waiting',
    inProgress: 'In progress',
  }

  /** The tile whose tasks are shown under the row. */
  let opened = $state<TileKey | null>(null)
  let tileTasks = $state.raw<Task[] | null>(null)
  let tileTotal = $state(0)
  let tileFailed = $state(false)
  let tileRequest = 0

  $effect(() => {
    void data.revision
    const key = opened
    const narrow: TaskQuery = JSON.parse(filterKey)
    if (!key) return
    const request = ++tileRequest
    tileFailed = false
    const query = combineQueries(tileQuery(key, health.cachedAt === null ? new Date() : readFor), narrow)
    ;(query ? listTasks(query) : Promise.resolve({ items: [], total: 0 }))
      .then((page) => {
        if (request !== tileRequest) return
        tileTasks = page.items
        tileTotal = page.total
      })
      .catch((e) => {
        if (request !== tileRequest || handleApiError(e)) return
        console.error('Could not load the tile.', e)
        tileFailed = true
      })
  })

  // A new tile starts empty rather than show the last one's tasks.
  $effect.pre(() => {
    void opened
    tileTasks = null
  })

  /** The tasks with a card on the page: a menu on a selected one acts on these only. */
  const listed = (): Task[] => [...(tileTasks ?? []), ...(result?.overdueList ?? []), ...(result?.chaseUp ?? [])]

  function showOnBoard() {
    if (!opened) return
    Object.assign(filter, tileFilter(opened, new Date()))
    goTo('board')
  }

  $effect(() => {
    // Read so that a change or a Retry runs this again.
    void data.revision
    void attempt
    const narrow: TaskQuery = JSON.parse(filterKey)
    const milestoneIds: number[] = JSON.parse(milestoneKey)
    const request = ++latest
    const timer = setTimeout(() => load(request, narrow, milestoneIds), debounce.delay(narrow))
    return () => {
      clearTimeout(timer)
      latest++
    }
  })
</script>

{#snippet tile(key: TileKey, label: string, count: number, overdue = false)}
  <li>
    <button
      type="button"
      class={['tile', { overdue }]}
      aria-expanded={opened === key}
      aria-controls="tile-list"
      onclick={() => (opened = opened === key ? null : key)}
    >
      <span class="count">{count}</span>
      <span>
        {#if overdue}
          <strong aria-hidden="true">!</strong>
        {/if}
        {label}
      </span>
    </button>
  </li>
{/snippet}

{#snippet milestoneName(id: number, label: string)}
  <button type="button" class="name" aria-haspopup="dialog" title="Edit, reach or delete" onclick={(event) => void openMilestone(id, event.currentTarget)}>{label}</button>
{/snippet}

{#snippet groupChips(options: { id: number; label: string }[])}
  <ul class="groups">
    {#each options as { id, label } (id)}
      {@const group = groupsById.get(id)!}
      <li>
        <button type="button" aria-haspopup="dialog" title="Edit, archive or delete" onclick={(event) => void openGroup(id, event.currentTarget)}>
          <!-- The name is written next to the mark, so screen readers need it only once. -->
          <span aria-hidden="true"><GroupMark groups={[group]} /></span>
          <span>{label}</span>
          <span class="empty">{result?.taskCounts.get(id) ?? group.taskCount}</span>
        </button>
      </li>
    {/each}
  </ul>
{/snippet}

{#snippet taskList(title: string, tasks: Task[], empty: string)}
  <section>
    <h2>{title}</h2>
    {#if tasks.length === 0}
      <p class="empty">{empty}</p>
    {:else}
      <ul>
        {#each tasks as task (task.id)}
          <li>
            <TaskCard
              {task}
              groups={groupsOf(task, data.groups)}
              size="compact"
              selected={selected.has(task.id)}
              onselect={(event) => selectOnClick(task.id, event)}
              onopen={(card) => void openTask(task.id, card, undefined, task)}
              onedit={(card) => void editTask(task.id, card, undefined, task)}
              onmenu={(event, card) => openTaskMenu(event, card, task, listed())}
            />
          </li>
        {/each}
      </ul>
    {/if}
  </section>
{/snippet}

<FirstSteps />

{#if failed}
  <p class="error" role="alert">Could not load the dashboard.</p>
  <button type="button" onclick={() => attempt++}>Retry</button>
{:else if !result}
  <p class="empty">Loading…</p>
{:else}
  <ul class="tiles">
    {@render tile('overdue', 'Overdue', result.counts.overdue, true)}
    {@render tile('dueThisWeek', 'Due this week', result.counts.dueThisWeek)}
    {@render tile('waiting', 'Waiting', result.counts.waiting)}
    {@render tile('inProgress', 'In progress', result.counts.inProgress)}
  </ul>

  {#if opened}
    <section id="tile-list" class="opened" aria-label={TILE_LABELS[opened]}>
      <div class="opened-head">
        <h2>{TILE_LABELS[opened]}</h2>
        <button type="button" class="link" onclick={showOnBoard}>Show on the Board ›</button>
      </div>
      {#if tileFailed}
        <p class="error" role="alert">Could not load these tasks.</p>
      {:else if tileTasks === null}
        <p class="empty">Loading…</p>
      {:else if tileTasks.length === 0}
        <p class="empty">None.</p>
      {:else}
        <ul>
          {#each tileTasks as task (task.id)}
            <li>
              <TaskCard
                {task}
                groups={groupsOf(task, data.groups)}
                size="compact"
                selected={selected.has(task.id)}
                onselect={(event) => selectOnClick(task.id, event)}
                onopen={(card) => void openTask(task.id, card, undefined, task)}
                onedit={(card) => void editTask(task.id, card, undefined, task)}
                onmenu={(event, card) => openTaskMenu(event, card, task, listed())}
              />
            </li>
          {/each}
        </ul>
        {#if tileTotal > tileTasks.length}
          <p class="empty">Showing {tileTasks.length} of {tileTotal}.</p>
        {/if}
      {/if}
    </section>
  {/if}

  <div class="columns">
    {@render taskList('Overdue', result.overdueList, 'Nothing overdue.')}
    {@render taskList('Chase up', result.chaseUp, 'Nothing to chase up.')}

    <section>
      <h2 tabindex="-1" data-focus="milestones">Milestones</h2>
      {#if milestones.length === 0}
        <p class="empty">
          {#if data.loading}
            Loading…
          {:else if filter.milestoneId === null}
            No open milestones.
          {:else}
            The filtered milestone is not open.
          {/if}
        </p>
      {:else}
        <ul>
          {#each milestoneOptions(milestones, data.groups) as { id, label } (id)}
            {@const progress = result.progress.get(id)}
            {@const milestone = byId.get(id)}
            <li class="milestone">
              {@render milestoneName(id, label)}
              {#if milestone}<span class="empty">{milestoneNote(milestone)}</span>{/if}
              {#if progress}
                {@const percent = milestonePercent(progress.done, progress.open)}
                <span class="empty">{percent}% ({progress.done} of {progress.done + progress.open} done)</span>
                <progress max="100" value={percent} aria-label="{label} progress"></progress>
              {:else}
                <span class="empty">Loading…</span>
              {/if}
            </li>
          {/each}
        </ul>
      {/if}
      {#if reached.length > 0}
        <details class="more">
          <summary>Reached ({reached.length})</summary>
          <ul>
            {#each milestoneOptions(reached, allGroups) as { id, label } (id)}
              <li class="milestone">
                {@render milestoneName(id, label)}
                <span class="empty">{milestoneNote(byId.get(id)!)}</span>
              </li>
            {/each}
          </ul>
        </details>
      {/if}
    </section>
  </div>

  <section>
    <h2 tabindex="-1" data-focus="groups">By group</h2>
    {#if data.groups.length === 0}
      <p class="empty">{data.loading ? 'Loading…' : data.archivedGroups.length ? 'Every group is archived.' : 'No groups yet.'}</p>
    {:else}
      <!-- A group's taskCount comes from the API unfiltered, so say so rather than let it pass as filtered. -->
      {#if isFilterActive(filter)}
        <p class="empty">These counts ignore the search and filter.</p>
      {/if}
      {@render groupChips(groupOptions(data.groups))}
    {/if}
    {#if data.archivedGroups.length > 0}
      <details class="more">
        <summary>Archived ({data.archivedGroups.length})</summary>
        <!-- Labelled from every group, so an archived child still shows its parent. -->
        {@render groupChips(groupOptions(allGroups).filter((o) => groupsById.get(o.id)?.archived))}
      </details>
    {/if}
  </section>
{/if}

<style>
  ul {
    display: grid;
    /* An automatic track would grow to the width of the longest title. */
    grid-template-columns: minmax(0, 1fr);
    gap: 0.5rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  h2 {
    margin: 0 0 0.5rem;
    font-size: 1rem;
  }

  section {
    min-width: 0;
  }

  .tiles {
    grid-template-columns: repeat(auto-fit, minmax(9rem, 1fr));
  }

  .tiles li {
    display: grid;
  }

  .tile {
    display: grid;
    width: 100%;
    text-align: left;
    color: var(--fg);
    cursor: pointer;
    padding: 0.5rem 0.75rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
  }

  .tile:hover {
    border-color: var(--muted);
  }

  .tile[aria-expanded='true'] {
    border-color: var(--accent);
    box-shadow: 0 0 0 1px var(--accent);
  }

  .tile.overdue .count {
    color: var(--overdue);
  }

  .opened {
    margin-top: 0.5rem;
    padding: 0.75rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
  }

  .opened-head {
    display: flex;
    justify-content: space-between;
    align-items: baseline;
  }

  .count {
    font-size: 1.75rem;
    font-weight: 700;
    line-height: 1.2;
  }

  .overdue {
    color: var(--overdue);
  }

  .columns {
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

  .milestone {
    display: grid;
    overflow-wrap: anywhere;
  }

  progress {
    width: 100%;
    accent-color: var(--status-Done);
  }

  .groups {
    display: flex;
    flex-wrap: wrap;
  }

  .groups button {
    display: flex;
    align-items: center;
    gap: 0.375rem;
    padding: 0.25rem 0.6rem;
    text-align: left;
    background: transparent;
  }

  .groups button:hover {
    border-color: var(--muted);
  }

  /* A milestone's name reads as text, and opens it. */
  .name {
    justify-self: start;
    padding: 0;
    text-align: left;
    overflow-wrap: anywhere;
    background: transparent;
    border: 0;
  }

  .name:hover {
    text-decoration: underline;
  }

  .more {
    margin-top: 0.75rem;
  }

  .more summary {
    color: var(--muted);
    cursor: pointer;
  }

  .more ul {
    margin-top: 0.5rem;
  }
</style>
