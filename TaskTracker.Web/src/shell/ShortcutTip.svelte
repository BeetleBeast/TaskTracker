<script lang="ts">
  import Keys from '../components/Keys.svelte'
  import { comboOf, tipName, type Combo } from '../lib/shortcuts'

  // A tip under a button on hover or keyboard focus: its name, and its shortcut if it has one. Shown for
  // anything with aria-keyshortcuts, and for icon-only buttons (class icon-button), whose name is
  // otherwise only in a slow browser tooltip. One listener for the whole page, so a new button gets its
  // tip by setting the attribute or the class.

  const HOVER_DELAY_MS = 450
  const SELECTOR = '[aria-keyshortcuts], .icon-button'

  let tip = $state<{ name: string; combo: Combo; top: number; left: number } | null>(null)
  let timer: ReturnType<typeof setTimeout> | undefined
  let shownFor: Element | null = null
  /** The title taken off the element while its tip shows, so the browser's own tooltip does not show too. */
  let heldTitle: string | null = null

  const withTip = (target: EventTarget | null) => (target instanceof Element ? target.closest(SELECTOR) : null)

  function show(el: Element) {
    const name = tipName({ ariaLabel: el.getAttribute('aria-label'), title: el.getAttribute('title'), text: el.textContent ?? '' })
    const combo = comboOf(el.getAttribute('aria-keyshortcuts') ?? '')
    if (!name && combo.length === 0) return
    const box = el.getBoundingClientRect()
    shownFor = el
    heldTitle = el.getAttribute('title')
    if (heldTitle !== null) el.removeAttribute('title')
    // Kept on screen; the tip's own width is not known yet, so its centre is clamped.
    tip = { name, combo, top: box.bottom + 6, left: Math.min(window.innerWidth - 90, Math.max(90, box.left + box.width / 2)) }
  }

  function hide() {
    clearTimeout(timer)
    if (shownFor && heldTitle !== null) shownFor.setAttribute('title', heldTitle)
    tip = null
    shownFor = null
    heldTitle = null
  }

  function onpointerover(event: PointerEvent) {
    const el = withTip(event.target)
    if (el === shownFor) return
    hide()
    if (el && event.pointerType === 'mouse') timer = setTimeout(() => el.isConnected && show(el), HOVER_DELAY_MS)
  }

  function onfocusin(event: FocusEvent) {
    const el = withTip(event.target)
    // Only for the keyboard: a click focuses the button too. On a touch screen a field counts as
    // keyboard focus whenever it is tapped.
    if (window.matchMedia('(hover: none)').matches) return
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
  <!-- The element carries its own name and aria-keyshortcuts, so screen readers hear them there. -->
  <div class="tip" aria-hidden="true" style:top="{tip.top}px" style:left="{tip.left}px">
    {#if tip.name}<span class="name">{tip.name}</span>{/if}
    {#if tip.combo.length > 0}<Keys combo={tip.combo} />{/if}
  </div>
{/if}

<style>
  .tip {
    position: fixed;
    z-index: 30;
    display: flex;
    align-items: center;
    gap: 0.5rem;
    padding: 0.25rem 0.5rem;
    font-size: 0.8125rem;
    white-space: nowrap;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.4rem;
    box-shadow: 0 0.25rem 0.75rem rgb(0 0 0 / 0.2);
    transform: translateX(-50%);
    pointer-events: none;
  }
</style>
