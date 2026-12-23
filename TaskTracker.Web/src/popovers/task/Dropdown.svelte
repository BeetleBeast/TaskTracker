<script lang="ts">
  import { tick, type Snippet } from 'svelte'
  import { keptOnScreen, leftFor } from '../../lib/panel'

  // A button that opens a small panel under it: a chip's picker or a menu. Escape and a click
  // elsewhere close it without closing the window it sits in.

  let {
    label,
    children,
    class: className = '',
    name,
    title,
    heading,
    disabled = false,
    filled = false,
    tall = false,
  }: {
    label: Snippet
    /** Gets a function that closes the panel and gives the focus back. */
    children: Snippet<[() => void]>
    class?: string
    /** What the button is called when its text alone does not say. */
    name?: string
    title?: string
    /** Said at the top of the panel. */
    heading?: string
    disabled?: boolean
    /** Shown as set (a chip with a value). */
    filled?: boolean
    /** A long menu: as high as the screen allows before it scrolls. */
    tall?: boolean
  } = $props()

  let open = $state(false)
  let root: HTMLElement
  let trigger: HTMLButtonElement
  let panel = $state<HTMLElement>()
  let place = $state({ top: 0, left: 0 })
  const panelId = $props.id()

  // What is in it can grow while it is open, as the repeat controls do.
  $effect(() => {
    const shown = panel
    if (!shown) return
    const observer = new ResizeObserver(() => {
      place.top = keptOnScreen(place.top, shown.offsetHeight, window.innerHeight)
      place.left = leftOf(trigger.getBoundingClientRect(), shown)
    })
    observer.observe(shown)
    return () => observer.disconnect()
  })

  // The page's width without its scrollbar.
  const leftOf = (box: DOMRect, shown: HTMLElement) => leftFor(box, shown.offsetWidth, document.documentElement.clientWidth)

  async function toggle() {
    if (open) return close()
    const box = trigger.getBoundingClientRect()
    // Fixed, so the window's scroll box does not cut it off; kept on screen.
    place = { top: box.bottom + 4, left: box.left }
    open = true
    await tick()
    // How wide it is shows only now that it is drawn.
    if (panel) place.left = leftOf(box, panel)
    // Without room below it, as from a bar at the foot of the window, it opens upwards.
    const height = panel?.offsetHeight ?? 0
    if (place.top + height > window.innerHeight - 8 && box.top - 4 - height >= 8) place.top = box.top - 4 - height
    panel?.querySelector<HTMLElement>('a[href], button, input, select, textarea')?.focus()
  }

  function close() {
    open = false
    trigger?.focus()
  }

  function onkeydown(event: KeyboardEvent) {
    if (event.key !== 'Escape' || !open) return
    // The window must not close as well.
    event.preventDefault()
    event.stopPropagation()
    close()
  }

  function onpointerdown(event: PointerEvent) {
    if (open && !root.contains(event.target as Node)) open = false
  }
</script>

<!-- Scrolling away from the panel closes it; scrolling a long list inside it does not. -->
<svelte:window
  onpointerdowncapture={onpointerdown}
  onscrollcapture={(event) => {
    if (!panel?.contains(event.target as Node)) open = false
  }}
  onresize={() => (open = false)}
/>

<!-- svelte-ignore a11y_no_static_element_interactions -->
<span class="dropdown" bind:this={root} {onkeydown}>
  <button
    type="button"
    class={['trigger', className, { filled }]}
    aria-expanded={open}
    aria-controls={panelId}
    aria-label={name}
    {title}
    {disabled}
    bind:this={trigger}
    onclick={toggle}>{@render label()}</button
  >
  {#if open}
    <div class="panel" class:tall id={panelId} bind:this={panel} style:top="{place.top}px" style:left="{place.left}px">
      {#if heading}<p class="heading">{heading}</p>{/if}
      {@render children(close)}
    </div>
  {/if}
</span>

<style>
  .dropdown {
    display: inline-flex;
  }

  .panel {
    position: fixed;
    z-index: 40;
    display: grid;
    gap: 0.125rem;
    box-sizing: border-box;
    /* As wide as what is in it, wherever it stands, so the width measured still holds once it is moved. */
    width: max-content;
    min-width: 12rem;
    max-width: min(20rem, 100vw - 1rem);
    max-height: 22rem;
    overflow: auto;
    padding: 0.375rem;
    background: var(--bg);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
    box-shadow: 0 0.5rem 1.5rem rgb(0 0 0 / 0.3);
    font-size: 0.875rem;
  }

  .panel.tall {
    /* Set, not taken from what is in it, so a scrollbar takes its room from the rows. */
    grid-template-columns: minmax(0, 1fr);
    width: 19.25rem;
    max-height: calc(100dvh - 1rem);
  }

  .heading {
    margin: 0;
    padding: 0.125rem 0.5rem;
    color: var(--muted);
    font-size: 0.75rem;
    font-weight: 600;
  }

  /* Menu entries: a whole row each. */
  .panel :global(.option) {
    display: flex;
    justify-content: space-between;
    gap: 1rem;
    /* A link, unlike a button, would add its padding to the width. */
    box-sizing: border-box;
    width: 100%;
    padding: 0.3rem 0.5rem;
    text-align: left;
    background: transparent;
    border: 0;
    border-radius: 0.4rem;
    color: inherit;
    text-decoration: none;
  }

  .panel :global(.option:hover),
  .panel :global(.option:focus-visible),
  .panel :global(.option[aria-checked='true']) {
    background: var(--surface);
  }

  .panel :global(.option .hint) {
    color: var(--muted);
  }

  .panel :global(.option.danger) {
    color: var(--error);
  }
</style>
