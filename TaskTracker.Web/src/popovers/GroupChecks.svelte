<script lang="ts">
  import { t } from '../i18n'
  import type { Group } from '../api/types'
  import { groupColor } from '../lib/colors'
  import { groupTree, pickState, searchGroups } from '../lib/groups'
  import { data } from '../state/data.svelte'

  // A list of groups, one per row with its colour, children indented under their parent.

  /** `offered` narrows the list, for a task that not every group may hold. */
  let { selected = $bindable(), offered }: { selected: number[]; offered?: Group[] } = $props()

  /** More than this many groups and a search box shows. */
  const SEARCH_FROM = 7

  let query = $state('')
  const rows = $derived(groupTree(offered ?? data.groups))
  const colors = $derived(new Map(data.groups.map((g) => [g.id, groupColor(g)])))
  const searching = $derived(query.trim() !== '')
  const shown = $derived(searchGroups(rows, query))

  function toggle(id: number) {
    selected = selected.includes(id) ? selected.filter((s) => s !== id) : [...selected, id]
  }

  // The list sits in task forms, where Enter would add or save the task: here it picks the first match.
  function onkeydown(event: KeyboardEvent) {
    if (event.key !== 'Enter' || event.isComposing) return
    event.preventDefault()
    if (shown.length > 0) toggle(shown[0].id)
  }
</script>

<fieldset class="group-checks">
  <legend class="sr-only">{t.tasks.facts.groups}</legend>
  {#if rows.length === 0}
    <p class="none">{t.manage.noGroupsYet}</p>
  {:else}
    {#if rows.length >= SEARCH_FROM}
      <input type="search" class="find" autocomplete="off" aria-label={t.manage.findGroup} placeholder={t.manage.findGroupHint} bind:value={query} {onkeydown} />
    {/if}
    <div class="list">
      {#each shown as row (row.id)}
        {@const state = pickState(row, selected)}
        <label class="row" style:--depth={searching ? 0 : row.depth} title={row.path}>
          <input
            type="checkbox"
            checked={state === 'on'}
            indeterminate={state === 'some'}
            aria-label={row.path}
            onchange={() => toggle(row.id)}
          />
          <span class="dot" style:background={colors.get(row.id)}></span>
          <span class="name">{searching ? row.path : row.name}</span>
        </label>
      {:else}
        <p class="none">{t.manage.noGroupMatches}</p>
      {/each}
    </div>
    <div class="foot">
      <span>{selected.length === 0 ? t.manage.noneChosen : t.manage.chosen(selected.length)}</span>
      {#if selected.length > 0}
        <button type="button" class="link" onclick={() => (selected = [])}>{t.manage.clear}</button>
      {/if}
    </div>
  {/if}
</fieldset>

<style>
  .group-checks {
    display: grid;
    gap: 0.25rem;
    min-width: 12rem;
  }

  .find {
    width: 100%;
    margin-bottom: 0.25rem;
  }

  .list {
    display: grid;
    max-height: 15rem;
    overflow: auto;
    /* Room for the focus ring, which the scroll box would clip. */
    padding: 2px;
  }

  .row {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    min-width: 0;
    padding: 0.3rem 0.5rem;
    padding-left: calc(0.5rem + var(--depth) * 1.25rem);
    border-radius: 0.375rem;
    cursor: pointer;
  }

  .row:hover {
    background: var(--surface);
  }

  .dot {
    flex: none;
    width: 0.625rem;
    height: 0.625rem;
    border-radius: 50%;
    box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--fg) 30%, transparent);
  }

  .name {
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .foot {
    display: flex;
    justify-content: space-between;
    gap: 0.5rem;
    padding: 0.375rem 0.5rem 0;
    border-top: 1px solid var(--border);
    color: var(--muted);
    font-size: 0.8125rem;
  }

  .none {
    margin: 0.3rem 0.5rem;
    color: var(--muted);
  }
</style>
