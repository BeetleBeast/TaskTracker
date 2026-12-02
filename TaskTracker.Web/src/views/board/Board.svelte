<script lang="ts">
  import { BOARD_STATUSES } from '../../lib/board'
  import { toTaskQuery } from '../../lib/filter'
  import { filter } from '../../state/filter.svelte'
  import BoardColumn from './BoardColumn.svelte'

  // As text, so that a change which leaves the query the same does not reload the columns.
  const filterKey = $derived(JSON.stringify(toTaskQuery(filter)))
</script>

<div class="board">
  {#each BOARD_STATUSES as status (status)}
    <BoardColumn {status} {filterKey} />
  {/each}
</div>

<style>
  /* The board fills the window below the top bar, so that each column scrolls by itself. */
  .board {
    display: grid;
    grid-auto-flow: column;
    grid-auto-columns: minmax(14rem, 1fr);
    grid-template-rows: minmax(0, 1fr);
    gap: 0.75rem;
    height: calc(100dvh - var(--topbar-height, 3.5rem) - 2rem);
    min-height: 16rem;
    overflow-x: auto;
  }
</style>
