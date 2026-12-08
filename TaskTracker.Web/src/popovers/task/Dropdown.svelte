<script lang="ts">
  import { tick, type Snippet } from 'svelte'
  import { keptOnScreen } from '../../lib/panel'

  // A button that opens a small panel under it: a chip's picker or a menu. Escape and a click
  // elsewhere close it without closing the window it sits in.

  let {
    label,
    children,
    class: className = '',
    name,
    title,
    disabled = false,
    filled = false,
  }: {
    label: Snippet
    /** Gets a function that closes the panel and gives the focus back. */
    children: Snippet<[() => void]>
    class?: string
    /** What the button is called when its text alone does not say. */
    name?: string
    title?: string
    disabled?: boolean
    /** Shown as set (a chip with a value). */
    filled?: boolean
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
    const observer = new ResizeObserver(() => (place.top = keptOnScreen(place.top, shown.offsetHeight, window.innerHeight)))
    observer.observe(shown)
    return () => observer.disconnect()
  })

  async function toggle() {
    if (open) return close()
    const box = trigger.getBoundingClientRect()
    // Fixed, so the window's scroll box does not cut it off; kept on screen.
    place = { top: box.bottom + 4, left: Math.max(8, Math.min(box.left, window.innerWidth - 328)) }
    open = true
    await tick()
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
    <div class="panel" id={panelId} bind:this={panel} style:top="{place.top}px" style:left="{place.left}px">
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
    min-width: 12rem;
    max-width: 20rem;
    max-height: 22rem;
    overflow: auto;
    padding: 0.375rem;
    background: var(--bg);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
    box-shadow: 0 0.5rem 1.5rem rgb(0 0 0 / 0.3);
    font-size: 0.875rem;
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
