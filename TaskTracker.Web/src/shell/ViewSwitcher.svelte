<script lang="ts">
  import { VIEWS, type View } from '../lib/view'
  import { goTo, view } from '../state/view.svelte'

  const labels: Record<View, string> = { dashboard: 'Dashboard', board: 'Board', groups: 'Group map' }
</script>

<nav class="view-switcher" aria-label="Views">
  {#each VIEWS as name (name)}
    <button type="button" aria-current={view.current === name ? 'page' : undefined} onclick={() => goTo(name)}>
      {labels[name]}
    </button>
  {/each}
</nav>
