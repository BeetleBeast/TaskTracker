<script lang="ts">
  import { t } from '../i18n'
  import { PRIORITY_BAND_LABELS, priorityBand, priorityLabel } from '../lib/priority'

  // A task's priority on a card: a flag, the band and the number, coloured by band.
  let { priority }: { priority: number } = $props()

  const band = $derived(priorityBand(priority))
</script>

<span class={['priority', band]} title={t.tasks.priority.ofTen(priority)}>
  <svg width="11" height="11" viewBox="0 0 12 12" aria-hidden="true">
    <path d="M2.5 11V1.5M2.5 2h7l-1.75 2.75L9.5 7.5h-7" fill={band === 'high' ? 'currentColor' : 'none'} stroke="currentColor" stroke-width="1.25" stroke-linejoin="round" stroke-linecap="round" />
  </svg>
  <span class="text" aria-hidden="true">{priorityLabel(priority)}</span>
  <span class="sr-only">{t.tasks.priority.ofTenBand(priority, PRIORITY_BAND_LABELS[band])}</span>
</span>

<style>
  /* The first thing on a card's line to give way when it is narrow, so the group mark after it stays. */
  .priority {
    display: inline-flex;
    flex: 0 1 auto;
    align-items: center;
    gap: 0.2rem;
    min-width: 0;
    overflow: hidden;
    white-space: nowrap;
  }

  svg {
    flex: none;
  }

  .text {
    overflow: hidden;
    text-overflow: ellipsis;
  }

  .high {
    font-weight: 600;
    color: var(--priority-high);
  }

  .medium {
    color: var(--fg);
  }

  .low {
    color: var(--muted);
  }
</style>
