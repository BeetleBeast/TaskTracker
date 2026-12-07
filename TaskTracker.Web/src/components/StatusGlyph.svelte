<script lang="ts">
  import type { Status } from '../api/types'
  import { STATUS_LABELS } from '../lib/status'

  // The shape carries the status; the glyph takes the surrounding text colour.
  let { status, size = 16 }: { status: Status; size?: number } = $props()
</script>

<svg
  width={size}
  height={size}
  viewBox="0 0 16 16"
  fill="none"
  stroke="currentColor"
  stroke-width="1.5"
  stroke-linecap="round"
  stroke-linejoin="round"
  role="img"
  aria-label={STATUS_LABELS[status]}
>
  {#if status === 'Backlog'}
    <!-- Eight dashes around the 39.27 circumference. -->
    <circle cx="8" cy="8" r="6.25" stroke-dasharray="2.4 2.509" stroke-linecap="butt" />
  {:else if status === 'ToDo'}
    <circle cx="8" cy="8" r="6.25" />
  {:else if status === 'InProgress'}
    <circle cx="8" cy="8" r="6.25" />
    <path d="M8 1.75a6.25 6.25 0 0 1 0 12.5Z" fill="currentColor" />
  {:else if status === 'Waiting'}
    <circle cx="8" cy="8" r="6.25" />
    <path d="M8 4.5V8l2.5 1.5" />
  {:else if status === 'InReview'}
    <path d="M1.25 8S3.5 3.5 8 3.5 14.75 8 14.75 8 12.5 12.5 8 12.5 1.25 8 1.25 8Z" />
    <circle cx="8" cy="8" r="2" fill="currentColor" />
  {:else if status === 'Done'}
    <path d="M3 8.5l3.25 3.25L13 5" />
  {:else}
    <path d="M4 4l8 8M12 4l-8 8" />
  {/if}
</svg>

<style>
  svg {
    flex: none;
  }
</style>
