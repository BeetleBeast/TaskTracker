<script lang="ts">
  import type { Snippet } from 'svelte'
  import { sheetHistory } from './sheet-history'

  // A sheet that slides up from the bottom over the screen. A tap on the dimmed screen, Escape or Android's Back
  // closes it; focus stays inside while it is open.
  let { open, onclose, label, children }: { open: boolean; onclose: () => void; label: string; children: Snippet } = $props()

  let sheet = $state<HTMLElement>()

  $effect(() => {
    if (!open) return
    const before = document.activeElement as HTMLElement | null
    queueMicrotask(() => {
      if (sheet && !sheet.contains(document.activeElement)) sheet.querySelector<HTMLElement>('[autofocus], input, button')?.focus()
    })
    // Back on Android closes the sheet (see sheet-history).
    const leave = sheetHistory().enter(() => onclose())
    return () => {
      leave()
      before?.focus?.()
    }
  })

  function onkeydown(event: KeyboardEvent) {
    if (event.key === 'Escape') {
      event.preventDefault()
      onclose()
      return
    }
    if (event.key !== 'Tab' || !sheet) return
    const items = [...sheet.querySelectorAll<HTMLElement>('button, input, select, textarea, a[href]')].filter((el) => !el.hasAttribute('disabled'))
    if (items.length === 0) return
    const [first, last] = [items[0], items[items.length - 1]]
    if (event.shiftKey && document.activeElement === first) {
      event.preventDefault()
      last.focus()
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault()
      first.focus()
    }
  }
</script>

{#if open}
  <div class="scrim" onclick={onclose} aria-hidden="true"></div>
  <div class="sheet" role="dialog" aria-modal="true" aria-label={label} bind:this={sheet} {onkeydown} tabindex="-1">
    <div class="grab" aria-hidden="true"></div>
    {@render children()}
  </div>
{/if}

<style>
  .scrim {
    position: fixed;
    inset: 0;
    z-index: 40;
    background: rgb(0 0 0 / 0.35);
  }

  .sheet {
    position: fixed;
    left: 0;
    right: 0;
    bottom: 0;
    z-index: 41;
    max-height: calc(100dvh - 2rem);
    overflow-y: auto;
    box-sizing: border-box;
    padding: 0.625rem 1rem calc(1rem + env(safe-area-inset-bottom));
    border-radius: 1.25rem 1.25rem 0 0;
    background: var(--bg);
    color: var(--fg);
    box-shadow: 0 -6px 20px rgb(0 0 0 / 0.2);
    animation: rise 0.18s ease-out;
  }

  .grab {
    width: 2.25rem;
    height: 0.25rem;
    margin: 0 auto 0.625rem;
    border-radius: 2px;
    background: var(--border);
  }

  @keyframes rise {
    from {
      transform: translateY(2rem);
      opacity: 0;
    }
  }

  @media (prefers-reduced-motion: reduce) {
    .sheet {
      animation: none;
    }
  }
</style>
