<script lang="ts">
  import { t } from '../../i18n'
  import { getTask, listTasks } from '../../api/tasks'
  import type { Task } from '../../api/types'
  import { SEARCH_DEBOUNCE_MS } from '../../lib/filter'
  import { privateTasks } from '../../lib/sharing'

  // The tasks this one waits for: shown by title, found by typing part of one.

  let {
    ids = $bindable(),
    selfId = null,
    disabled = false,
    hidden = 0,
    offer = () => true,
  }: {
    ids: number[]
    selfId?: number | null
    disabled?: boolean
    /** How many more it waits for that you may not see; they stay whatever is changed here. */
    hidden?: number
    /** Which of the tasks found may be added. */
    offer?: (task: Task) => boolean
  } = $props()

  const MAX = 20
  let titles = $state<Record<number, string>>({})
  let query = $state('')
  let results = $state<Task[]>([])
  let searched = $state('')

  // Titles of the blockers this window has not seen yet.
  $effect(() => {
    for (const id of ids) {
      if (titles[id] !== undefined) continue
      titles[id] = t.tasks.number(id)
      getTask(id)
        .then((task) => (titles[id] = task.title))
        .catch(() => {})
    }
  })

  $effect(() => {
    const text = query.trim()
    if (!text) {
      results = []
      return
    }
    const timer = setTimeout(async () => {
      try {
        const page = await listTasks({ search: text, limit: 8 })
        if (query.trim() !== text) return
        results = page.items.filter((t) => t.id !== selfId)
        searched = text
      } catch {
        results = []
      }
    }, SEARCH_DEBOUNCE_MS)
    return () => clearTimeout(timer)
  })

  const choices = $derived(results.filter((found) => !ids.includes(found.id) && offer(found)))

  function add(task: Task) {
    titles[task.id] = task.title
    ids = [...ids, task.id]
    query = ''
    results = []
  }

  // Enter picks the first match; it must not save the task.
  function onkeydown(event: KeyboardEvent) {
    if (event.key !== 'Enter' || event.isComposing) return
    event.preventDefault()
    if (choices[0]) add(choices[0])
  }
</script>

<div class="blocked">
  {#if hidden > 0}<p class="hidden">{t.form.andHidden(privateTasks(hidden))}</p>{/if}
  {#if ids.length > 0}
    <ul>
      {#each ids as id (id)}
        <li>
          <span>{titles[id] ?? t.tasks.number(id)}</span>
          <button type="button" class="remove" aria-label={t.form.notBlockedBy(titles[id])} {disabled} onclick={() => (ids = ids.filter((x) => x !== id))}>×</button>
        </li>
      {/each}
    </ul>
  {/if}
  {#if !disabled && ids.length < MAX}
    <input type="search" autocomplete="off" placeholder={t.form.findTask} aria-label={t.form.addBlocker} bind:value={query} {onkeydown} />
    {#if choices.length > 0}
      <ul class="results">
        {#each choices as task (task.id)}
          <li><button type="button" class="option" onclick={() => add(task)}>{task.title}</button></li>
        {/each}
      </ul>
    {:else if query.trim() && searched === query.trim()}
      <p class="none">{t.form.noMatch}</p>
    {/if}
  {/if}
</div>

<style>
  .hidden {
    margin: 0;
    color: var(--muted);
  }

  .blocked {
    display: grid;
    gap: 0.25rem;
    min-width: 0;
  }

  ul {
    display: grid;
    gap: 0.125rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  li {
    display: flex;
    align-items: center;
    gap: 0.25rem;
    min-width: 0;
  }

  li > span {
    flex: 1;
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .remove {
    padding: 0 0.35rem;
    background: transparent;
    border: 0;
  }

  input {
    width: 100%;
  }

  .results {
    border: 1px solid var(--border);
    border-radius: 0.4rem;
    padding: 0.25rem;
  }

  .option {
    width: 100%;
    padding: 0.2rem 0.4rem;
    text-align: left;
    background: transparent;
    border: 0;
  }

  .option:hover {
    background: var(--surface);
  }

  .none {
    margin: 0;
    color: var(--muted);
  }
</style>
