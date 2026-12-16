<script lang="ts">
  import { t } from '../i18n'
  import { session } from '../state/session.svelte'
  import { phone, type Tab } from './app-state.svelte'

  const tabs: { tab: Tab; label: string }[] = [
    { tab: 'week', label: t.phone.week },
    { tab: 'progress', label: t.phone.progress },
    { tab: 'all', label: t.phone.all },
  ]
</script>

<!-- Nowhere to go before signing in. -->
{#if !session.needsLogin}
<nav class="tabbar" aria-label={t.phone.screens}>
  {#each tabs as { tab, label } (tab)}
    <button type="button" class:on={phone.tab === tab} aria-current={phone.tab === tab ? 'page' : undefined} onclick={() => (phone.tab = tab)}>
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
        {#if tab === 'week'}
          <rect x="3" y="5" width="18" height="16" rx="2" /><path d="M3 10h18M8 3v4M16 3v4" />
        {:else if tab === 'progress'}
          <path d="M4 18h16M4 12h10M4 6h6" />
        {:else}
          <rect x="3" y="3" width="7" height="7" rx="1" /><rect x="14" y="3" width="7" height="7" rx="1" /><rect x="3" y="14" width="7" height="7" rx="1" /><rect x="14" y="14" width="7" height="7" rx="1" />
        {/if}
      </svg>
      {label}
    </button>
  {/each}
</nav>
{/if}
