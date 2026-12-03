<script lang="ts">
  import { listGroups } from '../../api/groups'
  import { countTasks, listTasks, type TaskQuery } from '../../api/tasks'
  import { OPEN_STATUSES, type Task } from '../../api/types'
  import GroupMark from '../../components/GroupMark.svelte'
  import TaskCard from '../../components/TaskCard.svelte'
  import { dashboardQueries, milestonePercent, openMilestones } from '../../lib/dashboard'
  import { combineQueries, isFilterActive, searchDebounce, toTaskQuery } from '../../lib/filter'
  import { groupOptions, groupsOf, milestoneOptions } from '../../lib/groups'
  import { data } from '../../state/data.svelte'
  import { filter } from '../../state/filter.svelte'
  import { selected, selectOnClick } from '../../state/selection.svelte'
  import { moveTasks } from '../../state/status-changes.svelte'
  import { openTask } from '../../state/task-popover.svelte'
  import { handleApiError } from '../../state/session.svelte'

  async function fetchDashboard(narrow: TaskQuery, milestoneIds: number[]) {
    const queries = dashboardQueries(new Date())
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
  const groupsById = $derived(new Map(data.groups.map((g) => [g.id, g])))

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
      const loaded = await fetchDashboard(narrow, milestoneIds)
      if (request === latest) result = loaded
    } catch (e) {
      if (request !== latest || handleApiError(e)) return
      console.error('Could not load the dashboard.', e)
      result = null
      failed = true
    }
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

{#snippet tile(label: string, count: number, overdue = false)}
  <li class={['tile', { overdue }]}>
    <span class="count">{count}</span>
    <span>
      {#if overdue}
        <strong aria-hidden="true">!</strong>
      {/if}
      {label}
    </span>
  </li>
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
              onopen={(card) => void openTask(task.id, card)}
              oncomplete={() => void moveTasks([task], 'Done')}
            />
          </li>
        {/each}
      </ul>
    {/if}
  </section>
{/snippet}

{#if failed}
  <p class="error" role="alert">Could not load the dashboard.</p>
  <button type="button" onclick={() => attempt++}>Retry</button>
{:else if !result}
  <p class="empty">Loading…</p>
{:else}
  <ul class="tiles">
    {@render tile('Overdue', result.counts.overdue, true)}
    {@render tile('Due this week', result.counts.dueThisWeek)}
    {@render tile('Waiting', result.counts.waiting)}
    {@render tile('In progress', result.counts.inProgress)}
  </ul>

  <div class="columns">
    {@render taskList('Overdue', result.overdueList, 'Nothing overdue.')}
    {@render taskList('Chase up', result.chaseUp, 'Nothing to chase up.')}

    <section>
      <h2>Milestones</h2>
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
            <li class="milestone">
              <span>{label}</span>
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
    </section>
  </div>

  <section>
    <h2>By group</h2>
    {#if data.groups.length === 0}
      <p class="empty">{data.loading ? 'Loading…' : 'No groups yet.'}</p>
    {:else}
      <!-- A group's taskCount comes from the API unfiltered, so say so rather than let it pass as filtered. -->
      {#if isFilterActive(filter)}
        <p class="empty">These counts ignore the search and filter.</p>
      {/if}
      <ul class="groups">
        {#each groupOptions(data.groups) as { id, label } (id)}
          {@const group = groupsById.get(id)!}
          <li>
            <!-- The name is written next to the mark, so screen readers need it only once. -->
            <span aria-hidden="true"><GroupMark groups={[group]} /></span>
            <span>{label}</span>
            <span class="empty">{result.taskCounts.get(id) ?? group.taskCount}</span>
          </li>
        {/each}
      </ul>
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

  .tile {
    display: grid;
    padding: 0.5rem 0.75rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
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

  .groups li {
    display: flex;
    align-items: center;
    gap: 0.375rem;
    padding: 0.25rem 0.6rem;
    border: 1px solid var(--border);
    border-radius: 0.4rem;
  }
</style>
