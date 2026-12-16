<script lang="ts">
  import { t } from '../i18n'
  import { VIEWS, type View } from '../lib/view'
  import { goTo, view } from '../state/view.svelte'

  const labels: Record<View, string> = t.shell.views
</script>

<nav class="view-switcher" aria-label={t.shell.viewsLabel}>
  {#each VIEWS as name (name)}
    <button type="button" aria-current={view.current === name ? 'page' : undefined} onclick={() => goTo(name)}>
      {labels[name]}
    </button>
  {/each}
</nav>
