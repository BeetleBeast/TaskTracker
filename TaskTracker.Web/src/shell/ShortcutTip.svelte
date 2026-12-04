<script lang="ts">
  import Keys from '../components/Keys.svelte'
  import { comboOf, type Combo } from '../lib/shortcuts'

  // Shows the shortcut of any element with aria-keyshortcuts, under it, on hover or keyboard focus.
  // One listener for the whole page, so a new button gets its tip by setting the attribute.

  const HOVER_DELAY_MS = 450

  let tip = $state<{ combo: Combo; top: number; left: number } | null>(null)
  let timer: ReturnType<typeof setTimeout> | undefined
  let shownFor: Element | null = null

  const withShortcut = (target: EventTarget | null) =>
    target instanceof Element ? target.closest('[aria-keyshortcuts]') : null

  function show(el: Element) {
    const combo = comboOf(el.getAttribute('aria-keyshortcuts') ?? '')
    if (combo.length === 0) return
    const box = el.getBoundingClientRect()
    shownFor = el
    // Kept on screen; the tip's own width is not known yet, so its centre is clamped.
    tip = { combo, top: box.bottom + 6, left: Math.min(window.innerWidth - 60, Math.max(60, box.left + box.width / 2)) }
  }

  function hide() {
    clearTimeout(timer)
    tip = null
    shownFor = null
  }

  function onpointerover(event: PointerEvent) {
    const el = withShortcut(event.target)
    if (el === shownFor) return
    hide()
    if (el && event.pointerType === 'mouse') timer = setTimeout(() => el.isConnected && show(el), HOVER_DELAY_MS)
  }

  function onfocusin(event: FocusEvent) {
    const el = withShortcut(event.target)
    // Only for the keyboard: a click focuses the button too.
    if (el && el === event.target && el.matches(':focus-visible')) show(el)
  }
</script>

<svelte:window
  {onpointerover}
  {onfocusin}
  onfocusout={hide}
  onpointerdown={hide}
  onkeydown={hide}
  onscrollcapture={hide}
  onresize={hide}
/>

{#if tip}
  <!-- The element itself carries aria-keyshortcuts, so screen readers hear it there. -->
  <div class="tip" aria-hidden="true" style:top="{tip.top}px" style:left="{tip.left}px">
    <Keys combo={tip.combo} />
  </div>
{/if}

<style>
  .tip {
    position: fixed;
    z-index: 30;
    padding: 0.25rem 0.4rem;
    font-size: 0.8125rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.4rem;
    box-shadow: 0 0.25rem 0.75rem rgb(0 0 0 / 0.2);
    transform: translateX(-50%);
    pointer-events: none;
  }
</style>
