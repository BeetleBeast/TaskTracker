<script lang="ts">
  import type { Task } from '../api/types'
  import { t } from '../i18n'
  import { resultHint } from '../lib/group-map/find'
  import { SEARCH_DEBOUNCE_MS } from '../lib/filter'
  import { groupsOf } from '../lib/groups'
  import { data } from '../state/data.svelte'
  import { filter } from '../state/filter.svelte'
  import { findTasks, pickResult, search } from '../state/search.svelte'
  import { view } from '../state/view.svelte'

  // The search box. What is typed filters every view; on the Group map it also lists the matching
  // tasks, and choosing one goes to its card.

  let input: HTMLInputElement
  let box: HTMLDivElement
  let list = $state<HTMLUListElement>()
  /** Whether the list is wanted: from typing or focusing until Escape, a choice or leaving. */
  let open = $state(false)

  const words = t.shell.search

  /** A touch screen has no Ctrl+K to name. */
  const touch = globalThis.matchMedia?.('(hover: none)').matches === true

  const onMap = $derived(view.current === 'groups')
  const text = $derived(filter.search.trim())
  const shown = $derived(open && onMap && text !== '')
  /** Whether the results are for what is in the box now. */
  const current = $derived(search.text === text)

  export function focus() {
    input.focus()
    open = true
  }

  // Searches after a pause in typing, and again when the data has changed.
  $effect(() => {
    if (!shown) return
    void data.revision
    const wanted = text
    const timer = setTimeout(() => void findTasks(wanted), SEARCH_DEBOUNCE_MS)
    return () => clearTimeout(timer)
  })

  function pick(task: Task) {
    // Focus would be lost with the list.
    input.focus()
    open = false
    pickResult($state.snapshot(task))
  }

  const buttons = () => [...(list?.querySelectorAll('button') ?? [])]

  function close(event: KeyboardEvent) {
    // Also keeps Escape from clearing the box.
    event.preventDefault()
    open = false
    input.focus()
  }

  function oninputkeydown(event: KeyboardEvent) {
    if (!onMap || event.isComposing) return
    if (event.key === 'Escape' && shown) close(event)
    else if (event.key === 'ArrowDown') {
      event.preventDefault()
      open = true
      buttons()[0]?.focus()
    } else if (event.key === 'Enter') {
      event.preventDefault()
      open = true
      if (shown && current && search.results[0]) pick(search.results[0])
    }
  }

  function onlistkeydown(event: KeyboardEvent) {
    if (event.key === 'Escape') close(event)
    else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault()
      const all = buttons()
      const at = all.indexOf(event.target as HTMLButtonElement) + (event.key === 'ArrowDown' ? 1 : -1)
      if (at < 0) input.focus()
      else all[Math.min(at, all.length - 1)]?.focus()
    }
  }

  function onfocusout(event: FocusEvent) {
    if (!box.contains(event.relatedTarget as Node | null)) open = false
  }
</script>

<div class="search" bind:this={box} {onfocusout}>
  <input
    type="search"
    aria-label={words.tasks}
    aria-keyshortcuts="Control+K"
    placeholder={touch ? words.placeholder : words.placeholderKeys}
    bind:this={input}
    bind:value={filter.search}
    onfocus={() => (open = true)}
    oninput={() => (open = true)}
    onkeydown={oninputkeydown}
  />

  {#if shown}
    <!-- Pressing here must not take the focus from the box: not every browser gives it to a button. -->
    <!-- svelte-ignore a11y_no_static_element_interactions -->
    <div class="results" onmousedown={(event) => event.preventDefault()} onkeydown={onlistkeydown}>
      <p role="status">
        {#if !current}
          {words.searching}
        {:else if search.failed}
          {words.failed}
        {:else if search.results.length === 0}
          {words.none}
        {:else if search.total > search.results.length}
          {words.some(search.results.length, search.total)}
        {:else}
          {words.choose}
        {/if}
      </p>
      {#if current && search.results.length > 0}
        <ul aria-label={words.results} bind:this={list}>
          {#each search.results as task (task.id)}
            <li>
              <button type="button" onclick={() => pick(task)}>
                <span class="title">{task.title}</span>
                <span class="hint">{resultHint(task, groupsOf(task, data.groups).map((g) => g.name))}</span>
              </button>
            </li>
          {/each}
        </ul>
      {/if}
    </div>
  {/if}
</div>

<style>
  .search {
    position: relative;
    display: flex;
    flex: 1 1 10rem;
    min-width: 0;
    max-width: 24rem;
  }

  input {
    flex: 1;
    min-width: 0;
  }

  .results {
    position: absolute;
    top: calc(100% + 0.25rem);
    left: 0;
    box-sizing: border-box;
    width: max(100%, min(20rem, 100vw - 2rem));
    max-height: 60dvh;
    overflow: auto;
    padding: 0.25rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
    box-shadow: 0 0.5rem 1.5rem rgb(0 0 0 / 0.25);
  }

  p {
    margin: 0;
    padding: 0.25rem 0.4rem;
    font-size: 0.875rem;
    color: var(--muted);
  }

  ul {
    display: grid;
    gap: 0.25rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  button {
    display: grid;
    width: 100%;
    text-align: left;
  }

  .title,
  .hint {
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .hint {
    font-size: 0.75rem;
    color: var(--muted);
  }
</style>
