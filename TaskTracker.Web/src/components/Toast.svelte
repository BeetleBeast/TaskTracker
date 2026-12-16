<script lang="ts">
  import { t } from '../i18n'
  // Says what a change did, for 8 seconds, or for as long as it is `lasting`. It stays in the page while
  // empty, so that screen readers hear what is put into it.
  let {
    message,
    lasting = false,
    onundo,
    shortcut,
  }: { message: string; lasting?: boolean; onundo?: () => void; shortcut?: string } = $props()

  let expired = $state(false)

  $effect(() => {
    expired = false
    if (!message || lasting) return
    const timer = setTimeout(() => (expired = true), 8000)
    return () => clearTimeout(timer)
  })
</script>

<!-- Undo here must not close the popover it undoes something in. -->
<div role="status" data-keeps-popover>
  {#if message && !expired}
    <div class="toast">
      <span>{message}</span>
      {#if onundo}
        <button type="button" aria-keyshortcuts={shortcut} onclick={onundo}>{t.common.undo}</button>
      {/if}
    </div>
  {/if}
</div>

<style>
  .toast {
    display: flex;
    align-items: center;
    gap: 0.75rem;
    padding: 0.4rem 0.75rem;
    font-size: 0.875rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.5rem;
    box-shadow: 0 0.25rem 0.75rem rgb(0 0 0 / 0.25);
  }
</style>
